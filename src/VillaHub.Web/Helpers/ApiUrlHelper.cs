using System.Globalization;

namespace VillaHub.Web.Helpers;

public static class ApiUrlHelper
{
    public static string? Resolve(string baseUrl, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        if (Uri.TryCreate(path, UriKind.Absolute, out var absolute))
        {
            return absolute.ToString();
        }

        return $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }

    public static string Money(decimal amount) => "$" + amount.ToString("0.00", CultureInfo.InvariantCulture);
}
