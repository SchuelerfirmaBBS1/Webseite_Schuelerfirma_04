using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>
/// The images of products: creates, changes and deletes images together with their assignment
/// (<see cref="ProductImage"/>). Products load their assignments with the image records through
/// <see cref="IProductRepository"/>; the files are read through <see cref="IImageRepository"/>.
/// </summary>
/// <remarks>
/// <para>
/// An image is always addressed together with its product: an image id with the id of another product is treated
/// as unknown, so a URL cannot be rewritten to reach an image of a hidden product.
/// </para>
/// <para>
/// At most one image per product is the main image: whenever an assignment is saved with
/// <see cref="ProductImage.IsPrimary"/> set, the other images of the product lose the flag in the same transaction.
/// Deleting a product deletes its images (<see cref="IProductRepository.DeleteAsync"/>).
/// </para>
/// </remarks>
public interface IProductImageRepository
{
    /// <summary>
    /// Saves new images with their data as images of the product, all in one transaction: either every image is
    /// stored or none. They are appended in the given order after the existing images (positions continue after the
    /// highest one), and if the product has no main image yet, the first new image becomes it.
    /// </summary>
    /// <remarks>
    /// The product stays locked until the images are stored, so two uploads to the same product get different
    /// positions, and deleting the product at the same time either waits for the upload (and deletes its images too)
    /// or makes it fail with <see cref="ReferencedEntityNotFoundException"/>.
    /// </remarks>
    /// <returns>The new assignments in the given order, each with its <see cref="ProductImage.Image"/> (id set).</returns>
    /// <exception cref="ReferencedEntityNotFoundException">The product does not exist; nothing is stored.</exception>
    Task<IReadOnlyList<ProductImage>> AddAsync(
        int productId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the assignment with <see cref="ProductImage.Image"/> loaded, or <c>null</c> if the product has no such
    /// image.
    /// </summary>
    Task<ProductImage?> GetAsync(int productId, int imageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <see cref="ProductImage.SortOrder"/>, <see cref="ProductImage.IsPrimary"/> and the
    /// <see cref="Image.Description"/> of <see cref="ProductImage.Image"/> for the image identified by
    /// <see cref="ProductImage.ProductId"/> and <see cref="ProductImage.ImageId"/>. Runs one after the other with
    /// uploads to the same product, so the product keeps at most one main image.
    /// </summary>
    /// <returns><c>false</c> if the product has no such image.</returns>
    Task<bool> UpdateAsync(ProductImage assignment, CancellationToken cancellationToken = default);

    /// <summary>Deletes the image with its data and its assignment.</summary>
    /// <returns><c>false</c> if the product has no such image.</returns>
    Task<bool> DeleteAsync(int productId, int imageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the product has this image. With <paramref name="visibleOnly"/> only if visitors may see the product
    /// (active and in a visible category) – the same rule as <see cref="IProductRepository.GetVisibleProductByIdAsync"/>,
    /// applied in the query.
    /// </summary>
    Task<bool> ContainsAsync(int productId, int imageId, bool visibleOnly, CancellationToken cancellationToken = default);
}
