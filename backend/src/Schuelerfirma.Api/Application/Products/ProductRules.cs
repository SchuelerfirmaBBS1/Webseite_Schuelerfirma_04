using System.Globalization;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Products;

/// <summary>Validation rules for products and categories, shared by the request classes and the service.</summary>
public static class ProductRules
{
    /// <summary>
    /// Error message for a price that <see cref="IsValidPrice"/> rejects. Names both limits, so a too high price is
    /// understood as well; built from <see cref="Product.PriceMaxValue"/> so text and rule cannot drift apart.
    /// </summary>
    public static readonly string InvalidPriceMessage =
        $"Der Preis muss zwischen 0 und {FormatEuro(Product.PriceMaxValue)} liegen und darf höchstens zwei Nachkommastellen haben.";

    /// <summary>Whether <paramref name="price"/> is between 0 and the column maximum with at most two decimal places.</summary>
    public static bool IsValidPrice(decimal price) =>
        price >= 0
        && price <= Product.PriceMaxValue
        && decimal.Round(price, Product.PriceDecimalPlaces) == price;

    /// <summary>Removes leading and trailing white space; an empty or blank text becomes <c>null</c>.</summary>
    public static string? NormalizeOptional(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // German number format without depending on installed cultures (e.g. 99.999.999,99).
    private static string FormatEuro(decimal amount) =>
        amount.ToString("N2", new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });
}
