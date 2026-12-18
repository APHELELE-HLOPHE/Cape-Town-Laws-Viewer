using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaLawsViewer;

public class PagedResult
{
    [JsonPropertyName("count")] public int Count { get; set; }
    [JsonPropertyName("next")] public string? Next { get; set; }
    [JsonPropertyName("results")] public List<Law> Results { get; set; } = new();
}

public class Law
{
    [JsonPropertyName("title")] public string? Title { get; set; }
    [JsonPropertyName("frbr_uri")] public string? FrbrUri { get; set; }
    [JsonPropertyName("publication_date")] public string? PublicationDate { get; set; }
    [JsonPropertyName("commencement_date")] public string? CommencementDate { get; set; }
    [JsonPropertyName("commenced")] public bool? Commenced { get; set; }
    [JsonPropertyName("repeal")] public JsonElement? Repeal { get; set; }
    [JsonPropertyName("repealed")] public JsonElement? Repealed { get; set; }

    public DateOnly? Commencement => ParseDate(CommencementDate);
    public DateOnly? Publication => ParseDate(PublicationDate);
    public bool IsRepealed => IsSet(Repeal) || IsSet(Repealed);

    public string Status(DateOnly today)
    {
        if (IsRepealed) return "Repealed";
        if (Commencement > today) return "Starts later";
        if (Commenced == false) return "Not commenced";
        if (Commencement is null) return "Date unknown";
        return "In force";
    }
    public int SortGroup(DateOnly today) => Status(today) switch
    {
        "In force" => 0,
        "Date unknown" => 1,
        "Starts later" or "Not commenced" => 2,
        _ => 3
    };

    private static bool IsSet(JsonElement? e) =>
        e?.ValueKind is JsonValueKind.True or JsonValueKind.Object;

    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var date) ? date : null;
}