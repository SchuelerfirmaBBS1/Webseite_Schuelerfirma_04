namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Reads enum values from requests exactly as written. The API has no <c>JsonStringEnumConverter</c>, and ASP.NET Core
/// would accept numbers (<c>2</c>) and other spellings (<c>sent</c>) for enum parameters; a number outside the enum would
/// even be stored. So requests take such values as <c>string?</c> and parse them here.
/// </summary>
internal static class ExactEnum
{
    /// <summary>Accepts only a name of <typeparamref name="TEnum"/>, case-sensitive; never a number.</summary>
    public static bool TryParse<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.Ordinal))
            {
                result = candidate;
                return true;
            }
        }

        result = default;
        return false;
    }

    /// <summary>Validation message listing the allowed names, e.g. „Erlaubt sind New, InProgress und Done.“</summary>
    public static string AllowedMessage<TEnum>()
        where TEnum : struct, Enum
    {
        var names = Enum.GetNames<TEnum>();
        var list = names.Length == 1 ? names[0] : $"{string.Join(", ", names[..^1])} und {names[^1]}";
        return $"Erlaubt sind {list}.";
    }
}
