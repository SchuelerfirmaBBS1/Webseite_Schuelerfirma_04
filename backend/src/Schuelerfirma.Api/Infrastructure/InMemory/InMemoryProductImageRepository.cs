using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>In-memory <see cref="IProductImageRepository"/> for development and tests.</summary>
public sealed class InMemoryProductImageRepository(InMemoryStore store) : IProductImageRepository
{
    /// <inheritdoc />
    public Task<IReadOnlyList<ProductImage>> AddAsync(
        int productId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(images);

        // The lock plays the part of the transaction and of the locked product row.
        lock (store.Sync)
        {
            if (!store.Products.Exists(p => p.ProductId == productId))
            {
                throw new ReferencedEntityNotFoundException(nameof(Product));
            }

            var existing = store.ProductImages.Where(p => p.ProductId == productId).ToList();
            var nextSortOrder = existing.Count == 0 ? 0 : existing.Max(p => p.SortOrder) + 1;
            var needsMainImage = !existing.Exists(p => p.IsPrimary);

            var added = new List<ProductImage>(images.Count);
            foreach (var (image, data) in images)
            {
                var storedImage = InMemoryStore.Copy(image);
                storedImage.ImageId = ++store.LastImageId;
                var storedAssignment = new ProductImage
                {
                    ImageId = storedImage.ImageId,
                    ProductId = productId,
                    SortOrder = nextSortOrder + added.Count,
                    IsPrimary = needsMainImage && added.Count == 0,
                };

                store.Images.Add(storedImage);
                store.ImageContents[storedImage.ImageId] = new ImageContent { ImageId = storedImage.ImageId, Data = [.. data] };
                store.ProductImages.Add(storedAssignment);
                added.Add(store.Materialize(storedAssignment));
            }

            return Task.FromResult<IReadOnlyList<ProductImage>>(added);
        }
    }

    /// <inheritdoc />
    public Task<ProductImage?> GetAsync(int productId, int imageId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var stored = Find(productId, imageId);
            return Task.FromResult(stored is null ? null : store.Materialize(stored));
        }
    }

    /// <inheritdoc />
    public Task<bool> UpdateAsync(ProductImage assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        lock (store.Sync)
        {
            var stored = Find(assignment.ProductId, assignment.ImageId);
            if (stored is null)
            {
                return Task.FromResult(false);
            }

            if (assignment.IsPrimary)
            {
                ClearPrimary(stored.ProductId);
            }

            stored.SortOrder = assignment.SortOrder;
            stored.IsPrimary = assignment.IsPrimary;
            store.Images.Single(i => i.ImageId == stored.ImageId).Description = assignment.Image?.Description;
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(int productId, int imageId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            if (Find(productId, imageId) is null)
            {
                return Task.FromResult(false);
            }

            store.RemoveImage(imageId);
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public Task<bool> ContainsAsync(int productId, int imageId, bool visibleOnly, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            return Task.FromResult(Find(productId, imageId) is not null && (!visibleOnly || IsVisible(productId)));
        }
    }

    // Called inside the lock.
    private ProductImage? Find(int productId, int imageId) =>
        store.ProductImages.Find(p => p.ImageId == imageId && p.ProductId == productId);

    // Called inside the lock. Active and in a visible category.
    private bool IsVisible(int productId) =>
        store.Products.Find(p => p.ProductId == productId) is { IsActive: true } product
        && store.Categories.Exists(c => c.CategoryId == product.CategoryId && c.IsVisible);

    // Called inside the lock.
    private void ClearPrimary(int productId)
    {
        foreach (var other in store.ProductImages.Where(p => p.ProductId == productId))
        {
            other.IsPrimary = false;
        }
    }
}
