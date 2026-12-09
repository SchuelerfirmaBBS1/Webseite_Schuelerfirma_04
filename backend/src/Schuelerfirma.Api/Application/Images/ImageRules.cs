using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Images;

/// <summary>Rules for the editable fields of an image (<see cref="ImageInput"/>), the same for every owner.</summary>
public static class ImageRules
{
    /// <summary>
    /// Removes leading and trailing white space from the description (blank means none) and checks its length and
    /// the position.
    /// </summary>
    /// <returns>The normalized description, or the field and message of the first invalid input.</returns>
    public static ImageInputCheck Check(ImageInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        if (description?.Length > Image.DescriptionMaxLength)
        {
            return ImageInputCheck.Invalid(
                nameof(ImageInput.Description),
                $"Die Beschreibung darf höchstens {Image.DescriptionMaxLength} Zeichen lang sein.");
        }

        if (input.SortOrder is < 0 or > ImageInput.MaxSortOrder)
        {
            return ImageInputCheck.Invalid(nameof(ImageInput.SortOrder), ImageInput.InvalidSortOrderMessage);
        }

        return new ImageInputCheck(description, null, null);
    }
}

/// <summary>Result of <see cref="ImageRules.Check"/>.</summary>
/// <param name="Description">The normalized description to store, if the input is valid.</param>
/// <param name="Field">The invalid input (property name of <see cref="ImageInput"/>), or <c>null</c>.</param>
/// <param name="Message">German message for <paramref name="Field"/>, or <c>null</c>.</param>
public sealed record ImageInputCheck(string? Description, string? Field, string? Message)
{
    /// <summary>Whether the input is valid.</summary>
    public bool IsValid => Field is null;

    /// <summary>An input is invalid.</summary>
    public static ImageInputCheck Invalid(string field, string message) => new(null, field, message);
}
