using System.Globalization;

namespace LisbergThreads.Studio.Services;

public static class Formatting
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static string Price(decimal amount) => string.Create(Danish, $"{amount:N2} kr.");

    // The API stores UTC without a time zone marker.
    public static string Date(DateTime value)
    {
        var local = value.Kind == DateTimeKind.Local ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();
        return local.ToString("d. MMM yyyy 'kl.' HH:mm", Danish);
    }

    // Accepts "249,95" and "249.95"; thousands separators are rejected rather than guessed.
    public static bool TryParsePrice(string? text, out decimal price) =>
        decimal.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
            out price);

    public static string PriceInput(decimal price) => price.ToString("0.##", Danish);
}
