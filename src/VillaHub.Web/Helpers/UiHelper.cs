namespace VillaHub.Web.Helpers;

public static class UiHelper
{
    private const string SvgOpen =
        "<svg class=\"icon\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\">";

    public static string AmenityIcon(string? name)
    {
        var key = (name ?? string.Empty).ToLowerInvariant();
        var body = key switch
        {
            var k when k.Contains("wifi") || k.Contains("internet") =>
                "<path d=\"M5 12.5a10 10 0 0 1 14 0\"/><path d=\"M8.5 16a5 5 0 0 1 7 0\"/><circle cx=\"12\" cy=\"19.2\" r=\".8\" fill=\"currentColor\" stroke=\"none\"/><path d=\"M2 9a14 14 0 0 1 20 0\"/>",
            var k when k.Contains("pool") =>
                "<path d=\"M2 17c2 1.2 4 1.2 6 0s4-1.2 6 0 4 1.2 6 0\"/><path d=\"M2 21c2 1.2 4 1.2 6 0s4-1.2 6 0 4 1.2 6 0\"/><path d=\"M8 15V6a2 2 0 0 1 4 0\"/><path d=\"M16 15V6a2 2 0 0 0-4 0\"/><path d=\"M8 10h8\"/>",
            var k when k.Contains("air") || k.Contains("cool") =>
                "<path d=\"M12 2v20M4.2 6.5l15.6 11M19.8 6.5l-15.6 11\"/><path d=\"M9 4l3 2 3-2M9 20l3-2 3 2\"/>",
            var k when k.Contains("parking") || k.Contains("car") =>
                "<rect x=\"3\" y=\"5\" width=\"18\" height=\"14\" rx=\"3\"/><path d=\"M7 15h10M7 11h1M16 11h1\"/><path d=\"M6.5 9l1-3h9l1 3\"/>",
            var k when k.Contains("kitchen") || k.Contains("cook") =>
                "<path d=\"M4 3v8a2 2 0 0 0 4 0V3M6 3v18\"/><path d=\"M15 3c-1.5 2-2 4-2 6s.5 3 2 3v9\"/><path d=\"M18 3v6\"/>",
            var k when k.Contains("tv") =>
                "<rect x=\"3\" y=\"5\" width=\"18\" height=\"12\" rx=\"2\"/><path d=\"M8 21h8M12 17v4\"/>",
            var k when k.Contains("washer") || k.Contains("laundry") =>
                "<rect x=\"4\" y=\"3\" width=\"16\" height=\"18\" rx=\"2\"/><circle cx=\"12\" cy=\"14\" r=\"4\"/><path d=\"M8 7h.01M11 7h.01\"/>",
            var k when k.Contains("pet") || k.Contains("dog") =>
                "<circle cx=\"7\" cy=\"9\" r=\"1.5\"/><circle cx=\"12\" cy=\"6.5\" r=\"1.5\"/><circle cx=\"17\" cy=\"9\" r=\"1.5\"/><path d=\"M8 15c0-2.5 1.8-4 4-4s4 1.5 4 4c0 2.2-1.6 3.6-3 3.8-.4.1-.7.2-1 .2s-.6-.1-1-.2c-1.4-.2-3-1.6-3-3.8Z\"/>",
            var k when k.Contains("sea") || k.Contains("view") =>
                "<path d=\"M2 18c2 1.2 4 1.2 6 0s4-1.2 6 0 4 1.2 6 0\"/><path d=\"M2 13c2 1.2 4 1.2 6 0s4-1.2 6 0 4 1.2 6 0\"/><circle cx=\"17\" cy=\"6\" r=\"2.5\"/><path d=\"M3 9l4-4 3 3\"/>",
            var k when k.Contains("bbq") || k.Contains("grill") =>
                "<path d=\"M12 3c1.5 2.5-1 4 0 6.5 1-1 2-1.7 2-3.5 2 1.5 4 3.5 4 6a6 6 0 0 1-12 0c0-2 1-4 2.5-5.5.5 1.2 1 2 2.5 2.5C9 7 10 5 12 3Z\"/>",
            var k when k.Contains("gym") || k.Contains("fitness") =>
                "<path d=\"M6 7v10M3 9v6M18 7v10M21 9v6M6 12h12\"/>",
            var k when k.Contains("breakfast") || k.Contains("coffee") =>
                "<path d=\"M4 8h13v5a5 5 0 0 1-5 5H9a5 5 0 0 1-5-5V8Z\"/><path d=\"M17 9h1.5a2.5 2.5 0 0 1 0 5H17\"/><path d=\"M7 2v2M11 2v2\"/>",
            _ =>
                "<path d=\"M3 11.5 12 4l9 7.5\"/><path d=\"M5 10v9h14v-9\"/><path d=\"M10 19v-5h4v5\"/>"
        };

        return SvgOpen + body + "</svg>";
    }

    public static string StatusClass(string? status) => (status ?? string.Empty).ToLowerInvariant() switch
    {
        "pending" => "status status--pending",
        "confirmed" => "status status--confirmed",
        "completed" => "status status--completed",
        "rejected" => "status status--rejected",
        "cancelled" => "status status--cancelled",
        _ => "status status--cancelled"
    };

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "VH";
        }

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0].Length >= 2 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
        }

        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }
}
