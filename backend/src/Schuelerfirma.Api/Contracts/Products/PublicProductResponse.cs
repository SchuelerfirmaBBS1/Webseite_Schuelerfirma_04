using Schuelerfirma.Api.Contracts.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Contracts.Products;

/// <summary>
/// A product as visitors see it. Own class for the public area: it has no internal fields (<c>IsActive</c>,
/// <c>IsPriceVisible</c>, file names), and a hidden price never leaves the server.
/// </summary>
/// <param name="Id">Id of the product.</param>
/// <param name="CategoryId">Id of the category.</param>
/// <param name="CategoryName">Name of the category.</param>
/// <param name="Name">Name (plain text).</param>
/// <param name="Description">Description (plain text), or <c>null</c>.</param>
/// <param name="Price">Price in euros, or <c>null</c> if there is none or it is hidden.</param>
/// <param name="Images">The images, ordered by <c>SortOrder</c>.</param>
public sealed record PublicProductResponse(
    int Id,
    int CategoryId,
    string CategoryName,
    string Name,
    string? Description,
    decimal? Price,
    IReadOnlyList<PublicImageResponse> Images)
{
    /// <summary>Maps a product that visitors may see; replaces a hidden price by <c>null</c>.</summary>
    public static PublicProductResponse From(Product product) => new(
        product.ProductId,
        product.CategoryId,
        product.Category?.Name ?? string.Empty,
        product.Name,
        product.Description,
        product.IsPriceVisible ? product.Price : null,
        [.. product.Images.Select(ProductImageResponses.ForPublic)]);
}

/// <summary>A category as visitors see it.</summary>
/// <param name="Id">Id of the category (for <c>?categoryId=</c>).</param>
/// <param name="Name">Name (plain text).</param>
/// <param name="Description">Description (plain text), or <c>null</c>.</param>
public sealed record PublicCategoryResponse(int Id, string Name, string? Description)
{
    /// <summary>Maps a visible category.</summary>
    public static PublicCategoryResponse From(Category category) =>
        new(category.CategoryId, category.Name, category.Description);
}
