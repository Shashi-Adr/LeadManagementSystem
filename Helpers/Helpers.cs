using System.Security.Claims;
using System.Text.RegularExpressions;
using LeadManagementSystem.Models;

namespace LeadManagementSystem.Helpers;

public static class UserExtensions
{
    public static int GetUserId(this ClaimsPrincipal p) =>
        int.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static bool IsAdmin(this ClaimsPrincipal p) => p.IsInRole(Roles.Admin);
}

public static class PhoneHelper
{
    /// <summary>Returns a clean 10-digit mobile number, or null if the input is not valid.</summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var digits = Regex.Replace(input, @"\D", "");
        if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..];
        else if (digits.Length == 11 && digits.StartsWith("0")) digits = digits[1..];
        return digits.Length == 10 ? digits : null;
    }
}
