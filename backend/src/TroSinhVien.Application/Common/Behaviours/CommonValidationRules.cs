using System.Globalization;
using System.Text.RegularExpressions;

namespace TroSinhVien.Application.Common.Behaviours;

/// <summary>
/// Các hàm kiểm tra dữ liệu đầu vào dùng chung cho FluentValidation Validators
/// </summary>
public static partial class CommonValidationRules
{
    [GeneratedRegex(@"^(0|\+84)[0-9]{9,10}$")]
    private static partial Regex VietnamPhoneRegex();

    [GeneratedRegex(@"^([0-9]{9}|[0-9]{12})$")]
    private static partial Regex CccdRegex();

    public static bool BeValidPhoneOrEmpty(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return true;
        var normalized = phone.Replace(" ", "").Replace(".", "").Replace("-", "").Trim();
        return VietnamPhoneRegex().IsMatch(normalized);
    }

    public static bool BeValidPhoneRequired(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return false;
        var normalized = phone.Replace(" ", "").Replace(".", "").Replace("-", "").Trim();
        return VietnamPhoneRegex().IsMatch(normalized);
    }

    public static bool BeValidCccdOrEmpty(string? cccd)
    {
        if (string.IsNullOrWhiteSpace(cccd)) return true;
        return CccdRegex().IsMatch(cccd.Trim());
    }

    public static bool BeValidCccdRequired(string? cccd)
    {
        if (string.IsNullOrWhiteSpace(cccd)) return false;
        return CccdRegex().IsMatch(cccd.Trim());
    }

    public static bool BeValidCalendarDateOrEmpty(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr)) return true;
        var s = dateStr.Trim();
        string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy" };
        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.Year >= 1900 && dt <= DateTime.UtcNow;

        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            return dt.Year >= 1900 && dt <= DateTime.UtcNow;

        return false;
    }
}
