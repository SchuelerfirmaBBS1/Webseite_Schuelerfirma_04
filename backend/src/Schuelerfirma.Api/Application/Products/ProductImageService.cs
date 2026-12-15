using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Products;

/// <summary>
/// Images of products: upload, edit and delete in the admin area, deliver to visitors. Controllers only translate
/// into HTTP; checks, rules and log entries live here.
/// </summary>
/// <remarks>
/// The files are checked and converted by <see cref="ImageUploadPreparer"/> (the same rules for every owner of images),
/// and only its result is stored. An upload with several files is checked completely first and then stored in one
/// transaction: if one file is rejected or storing fails, none is stored.
/// </remarks>
public sealed class ProductImageService(
    IProductRepository products,
    IProductImageRepository productImages,
    IImageRepository images,
    ImageUploadPreparer preparer,
    ILogger<ProductImageService> logger)
{
    /// <summary>
    /// Checks, converts and stores <paramref name="files"/> as new images of the product, appended after the existing
    /// ones. If the product has no main image yet, the first new image becomes it.
    /// </summary>
    /// <param name="actingUserId">The user who does this (for the log).</param>
    /// <param name="productId">The product.</param>
    /// <param name="files">The uploaded files.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The new images; invalid at <see cref="ImageUploadPreparer.FilesField"/> if a file is rejected, not found for an
    /// unknown product.
    /// </returns>
    public async Task<CatalogResult<IReadOnlyList<ProductImage>>> UploadAsync(
        int actingUserId, int productId, IReadOnlyList<ImageUpload> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        // Checked before the files are processed; the repository checks again while storing.
        if (await products.GetByIdAsync(productId, cancellationToken) is null)
        {
            return CatalogResult<IReadOnlyList<ProductImage>>.NotFound;
        }

        var prepared = await preparer.PrepareAsync(files, cancellationToken);
        if (!prepared.IsAccepted)
        {
            if (prepared.RejectedFileName is not null)
            {
                logger.LogInformation(
                    "User {ActorId} uploaded a rejected image {FileName} for product {ProductId}: {Rejection}",
                    actingUserId, LogText.Safe(prepared.RejectedFileName), productId, prepared.Rejection);
            }

            return CatalogResult<IReadOnlyList<ProductImage>>.Invalid(ImageUploadPreparer.FilesField, prepared.Message!);
        }

        IReadOnlyList<ProductImage> saved;
        try
        {
            // One transaction for all files: either the whole upload is stored or nothing.
            saved = await productImages.AddAsync(productId, prepared.Images, cancellationToken);
        }
        catch (ReferencedEntityNotFoundException)
        {
            // The product was deleted in the meantime.
            return CatalogResult<IReadOnlyList<ProductImage>>.NotFound;
        }

        foreach (var assignment in saved)
        {
            logger.LogInformation(
                "User {ActorId} uploaded image {ImageId} ({FileName}, {Length} bytes) to product {ProductId}",
                actingUserId, assignment.ImageId, LogText.Safe(assignment.Image?.FileName), assignment.Image?.Length, productId);
        }

        return CatalogResult<IReadOnlyList<ProductImage>>.Success(saved);
    }

    /// <summary>Changes description, position and main-image flag of an image of the product.</summary>
    /// <returns>The changed image; invalid with the field name, or not found.</returns>
    public async Task<CatalogResult<ProductImage>> UpdateAsync(
        int actingUserId, int productId, int imageId, ImageInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var check = ImageRules.Check(input);
        if (!check.IsValid)
        {
            return CatalogResult<ProductImage>.Invalid(check.Field!, check.Message!);
        }

        var assignment = new ProductImage
        {
            ProductId = productId,
            ImageId = imageId,
            Image = new Image { ImageId = imageId, Description = check.Description },
            SortOrder = input.SortOrder,
            IsPrimary = input.IsPrimary,
        };
        if (!await productImages.UpdateAsync(assignment, cancellationToken))
        {
            return CatalogResult<ProductImage>.NotFound;
        }

        logger.LogInformation(
            "User {ActorId} changed image {ImageId} of product {ProductId} (position {SortOrder}, main image {IsPrimary})",
            actingUserId, imageId, productId, input.SortOrder, input.IsPrimary);
        var saved = await productImages.GetAsync(productId, imageId, cancellationToken);
        return saved is null ? CatalogResult<ProductImage>.NotFound : CatalogResult<ProductImage>.Success(saved);
    }

    /// <summary>Deletes an image with its data. If it was the main image, the product has none until one is chosen.</summary>
    /// <returns>The deleted image as it was, or not found.</returns>
    public async Task<CatalogResult<ProductImage>> DeleteAsync(
        int actingUserId, int productId, int imageId, CancellationToken cancellationToken = default)
    {
        var assignment = await productImages.GetAsync(productId, imageId, cancellationToken);
        if (assignment is null || !await productImages.DeleteAsync(productId, imageId, cancellationToken))
        {
            return CatalogResult<ProductImage>.NotFound;
        }

        logger.LogInformation(
            "User {ActorId} deleted image {ImageId} ({FileName}) of product {ProductId}",
            actingUserId, imageId, LogText.Safe(assignment.Image?.FileName), productId);
        return CatalogResult<ProductImage>.Success(assignment);
    }

    /// <summary>The image file for the admin area, also of inactive products; <c>null</c> if the product has no such image.</summary>
    public async Task<ImageFile?> GetFileAsync(int productId, int imageId, CancellationToken cancellationToken = default) =>
        await productImages.ContainsAsync(productId, imageId, visibleOnly: false, cancellationToken)
            ? await images.GetFileAsync(imageId, cancellationToken)
            : null;

    /// <summary>The image file for visitors; <c>null</c> if unknown or if visitors may not see the product.</summary>
    public async Task<ImageFile?> GetVisibleFileAsync(int productId, int imageId, CancellationToken cancellationToken = default) =>
        await productImages.ContainsAsync(productId, imageId, visibleOnly: true, cancellationToken)
            ? await images.GetFileAsync(imageId, cancellationToken)
            : null;
}
