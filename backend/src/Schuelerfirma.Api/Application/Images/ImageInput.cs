namespace Schuelerfirma.Api.Application.Images;

/// <summary>The editable fields of an image.</summary>
/// <param name="Description">Description (alternative text), plain text; blank means none.</param>
/// <param name="SortOrder">Position in the list (0 to <see cref="MaxSortOrder"/>); lower values come first.</param>
/// <param name="IsPrimary">Whether this becomes the main image; the other images of the owner then lose the flag.</param>
public sealed record ImageInput(string? Description, int SortOrder, bool IsPrimary)
{
    /// <summary>
    /// Highest position that can be set. New images are appended after the highest position, so without a limit a
    /// position near <see cref="int.MaxValue"/> would overflow and put the next upload first.
    /// </summary>
    public const int MaxSortOrder = 1_000_000;

    /// <summary>Error message for a position outside 0 to <see cref="MaxSortOrder"/>.</summary>
    public const string InvalidSortOrderMessage = "Die Reihenfolge muss zwischen 0 und 1.000.000 liegen.";
}
