using System.Globalization;

namespace CnabInsight.Application.Rules;

public static class FieldValues
{
    public static bool IsNumeric(string value) => value.Length > 0 && value.All(char.IsAsciiDigit);

    public static bool TryDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static bool TryShortDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "ddMMyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static decimal Amount(string value) =>
        IsNumeric(value) ? decimal.Parse(value, CultureInfo.InvariantCulture) / 100m : 0m;

    public static int Number(string value) =>
        IsNumeric(value) && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;
}
