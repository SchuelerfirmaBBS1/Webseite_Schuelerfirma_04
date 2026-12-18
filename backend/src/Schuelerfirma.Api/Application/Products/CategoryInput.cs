namespace Schuelerfirma.Api.Application.Products;

/// <summary>The editable fields of a category, as the admin area sends them.</summary>
/// <param name="Name">Unique name (case-insensitive); leading and trailing spaces are removed.</param>
/// <param name="Description">
/// Optional description; leading and trailing spaces are removed and an empty text is stored as <c>null</c>.
/// </param>
/// <param name="IsVisible">Whether visitors see the category and its products.</param>
public sealed record CategoryInput(string Name, string? Description, bool IsVisible);
