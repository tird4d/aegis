using System.Globalization;

namespace Aegis.Review.Rules;

// Dates, times and amounts as a German reader expects them, the same on every machine.
public static class GermanFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("de-DE");
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    public static string Euro(decimal amount) => amount.ToString("N2", Culture) + " €";
    public static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", Culture);

    // Stored times are UTC, and the container runs in UTC too; the human works in Germany.
    public static string DateTime(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, Berlin).ToString("dd.MM.yyyy, HH:mm", Culture);
}
