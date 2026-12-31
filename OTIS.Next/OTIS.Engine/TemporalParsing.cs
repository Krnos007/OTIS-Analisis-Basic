using System.Globalization;
using System.Text.RegularExpressions;

namespace OTIS.Engine;

internal static class TemporalParsing
{
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd",
        "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy",
        "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy HH:mm", "MM/dd/yyyy",
        "dd/MM/yy HH:mm:ss", "dd/MM/yy HH:mm", "dd/MM/yy",
        "MM/dd/yy HH:mm:ss", "MM/dd/yy HH:mm", "MM/dd/yy",
        "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
        "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"
    ];

    public static DateTime? ParseDate(SourceRecord record)
    {
        var dateText = record.Normalized.GetValueOrDefault("date")?.Trim();
        var timeText = record.Normalized.GetValueOrDefault("time")?.Trim();
        TimeSpan? separateTime = null;
        if (!string.IsNullOrWhiteSpace(timeText))
        {
            if (!TimeSpan.TryParse(timeText, CultureInfo.InvariantCulture, out var parsedTime) || parsedTime < TimeSpan.Zero || parsedTime >= TimeSpan.FromDays(1))
                return null;
            separateTime = parsedTime;
        }
        if (string.IsNullOrWhiteSpace(dateText)) return null;

        // An ambiguous slash date (e.g. 04/05/2025) is rejected instead of guessed.
        var ambiguous = Regex.Match(dateText, @"^(\d{1,2})/(\d{1,2})/(?:\d{2}|\d{4})(?:\s+(.*))?$");
        if (ambiguous.Success)
        {
            var a = int.Parse(ambiguous.Groups[1].Value, CultureInfo.InvariantCulture);
            var b = int.Parse(ambiguous.Groups[2].Value, CultureInfo.InvariantCulture);
            if (a is >= 1 and <= 12 && b is >= 1 and <= 12 && a != b) return null;
        }

        if (DateTime.TryParseExact(dateText, DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind, out var result))
        {
            if (result.TimeOfDay == TimeSpan.Zero && separateTime.HasValue) result = result.Date + separateTime.Value;
            return result;
        }
        if (DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out result))
        {
            if (result.TimeOfDay == TimeSpan.Zero && separateTime.HasValue) result = result.Date + separateTime.Value;
            return result;
        }
        return null;
    }

    public static long? ParseDuration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) || number < 0 || number != decimal.Truncate(number) || number > long.MaxValue)
            return null;
        return (long)number;
    }

    public static string Band(DateTime date) => date.Hour switch
    {
        >= 0 and <= 5 => "madrugada",
        >= 6 and <= 11 => "mañana",
        >= 12 and <= 17 => "tarde",
        _ => "noche"
    };
}
