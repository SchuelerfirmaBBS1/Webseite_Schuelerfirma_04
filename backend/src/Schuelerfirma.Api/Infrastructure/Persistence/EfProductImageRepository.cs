using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core / MySQL implementation of <see cref="IProductImageRepository"/>. All images of an upload (records, data and
/// assignments) are written in one transaction while the product is locked (<see cref="ProductRowLock"/>); changing
/// an image takes the same lock, so the product keeps at most one main image.
/// </summary>
public sealed class EfProductImageRepository(IDbContextFactory<SchuelerfirmaDbContext> contextFactory) : IProductImageRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductImage>> AddAsync(
        int productId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(images);
        if (images.Count == 0)
        {
            return [];
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (!await ProductRowLock.TryLockAsync(db, productId, cancellationToken))
        {
            throw new ReferencedEntityNotFoundException(nameof(Product));
        }

        // Read under the lock, so a parallel upload cannot take the same positions or also claim the main image.
        var existing = db.ProductImages.Where(p => p.ProductId == productId);
        var nextSortOrder = (await existing.MaxAsync(p => (int?)p.SortOrder, cancellationToken) ?? -1) + 1;
        var needsMainImage = !await existing.AnyAsync(p => p.IsPrimary, cancellationToken);

        // Copies without navigations to the product, so EF does not try to insert it.
        List<ProductImage> assignments =
        [
            .. images.Select((image, index) => new ProductImage
            {
                ProductId = productId,
                SortOrder = nextSortOrder + index,
                IsPrimary = needsMainImage && index == 0,
                Image = new Image
                {
                    FileName = image.Image.FileName,
                    Description = image.Image.Description,
                    ContentType = image.Image.ContentType,
                    Length = image.Image.Length,
                },
            }),
        ];
        db.ProductImages.AddRange(assignments);
        await db.SaveChangesAsync(cancellationToken);

        // The content has no navigation to its image (see ImageContentConfiguration), so it needs the generated id.
        // One image per statement: several large images in one batch could exceed max_allowed_packet.
        for (var i = 0; i < assignments.Count; i++)
        {
            db.ImageContents.Add(new ImageContent { ImageId = assignments[i].ImageId, Data = images[i].Data });
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return [.. assignments.Select(Detached)];
    }

    /// <inheritdoc />
    public async Task<ProductImage?> GetAsync(int productId, int imageId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await Assignment(db, productId, imageId)
            .AsNoTracking()
            .Include(p => p.Image)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(ProductImage assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Same lock as an upload, which decides under it whether a new image becomes the main image: without it, an
        // upload could miss this not yet committed main image and the product would end up with two.
        if (!await ProductRowLock.TryLockAsync(db, assignment.ProductId, cancellationToken))
        {
            // The product is gone, and with it its images.
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (assignment.IsPrimary)
        {
            await ClearPrimaryAsync(db, assignment.ProductId, cancellationToken);
        }

        var updated = await Assignment(db, assignment.ProductId, assignment.ImageId).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(p => p.SortOrder, assignment.SortOrder)
                .SetProperty(p => p.IsPrimary, assignment.IsPrimary),
            cancellationToken);

        if (updated == 0)
        {
            // Unknown image: also undo clearing the main image of the product.
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var description = assignment.Image?.Description;
        await db.Images
            .Where(i => i.ImageId == assignment.ImageId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(i => i.Description, description), cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int productId, int imageId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Deleting the image removes its data and its assignment (ON DELETE CASCADE).
        var deleted = await db.Images
            .Where(i => i.ImageId == imageId && db.ProductImages.Any(p => p.ImageId == i.ImageId && p.ProductId == productId))
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    /// <inheritdoc />
    public async Task<bool> ContainsAsync(int productId, int imageId, bool visibleOnly, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await Assignment(db, productId, imageId)
            .AnyAsync(p => !visibleOnly || (p.Product!.IsActive && p.Product.Category!.IsVisible), cancellationToken);
    }

    private static IQueryable<ProductImage> Assignment(SchuelerfirmaDbContext db, int productId, int imageId) =>
        db.ProductImages.Where(p => p.ImageId == imageId && p.ProductId == productId);

    private static ProductImage Detached(ProductImage assignment) => new()
    {
        ImageId = assignment.ImageId,
        ProductId = assignment.ProductId,
        SortOrder = assignment.SortOrder,
        IsPrimary = assignment.IsPrimary,
        Image = new Image
        {
            ImageId = assignment.Image!.ImageId,
            FileName = assignment.Image.FileName,
            Description = assignment.Image.Description,
            ContentType = assignment.Image.ContentType,
            Length = assignment.Image.Length,
        },
    };

    private static Task<int> ClearPrimaryAsync(SchuelerfirmaDbContext db, int productId, CancellationToken cancellationToken) =>
        db.ProductImages
            .Where(p => p.ProductId == productId && p.IsPrimary)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.IsPrimary, false), cancellationToken);
}
