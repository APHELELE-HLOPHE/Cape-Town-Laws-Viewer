using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace SaLawsViewer;

public class LawsAfricaClient : IDisposable
{
    private readonly HttpClient _http;

    public LawsAfricaClient(string token)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri("https://api.laws.africa/v3/"),
            Timeout = TimeSpan.FromSeconds(60)
        };
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }
    public async Task<List<Law>> GetLawsAsync(string placeCode)
    {
        var laws = new List<Law>();
        string? url = $"akn/{placeCode}/.json";

        while (url != null)
        {
            using var response = await GetAsync(url);
            var page = await response.Content.ReadFromJsonAsync<PagedResult>()
                       ?? throw new InvalidOperationException("Empty response from the API.");

            laws.AddRange(page.Results);
            Console.Write($"\rLoaded {laws.Count} of {page.Count}...");
            url = page.Next;
        }

        Console.WriteLine();
        return laws;
    }

    public async Task<string> GetLawTextAsync(string frbrUri)
    {
        using var response = await GetAsync($"{frbrUri.TrimStart('/')}.html");
        return HtmlToText(await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpResponseMessage> GetAsync(string url)
    {
        var response = await _http.GetAsync(url);
        if (response.IsSuccessStatusCode) return response;

        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "401: the API token is missing or wrong.",
            HttpStatusCode.Forbidden => "403: your plan does not include this content.",
            HttpStatusCode.NotFound => "404: not found. Check the place code.",
            HttpStatusCode.TooManyRequests => "429: call limit reached. Try again later.",
            _ => $"{(int)response.StatusCode}: {response.ReasonPhrase}"
        };

        response.Dispose();
        throw new HttpRequestException(message);
    }

    private static string HtmlToText(string html)
    {
        var text = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", "",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\s+", " ");
        text = Regex.Replace(text,
            @"<br\s*/?>|</(p|div|section|h[1-6]|li|tr|table)>|<[^>]*class=""[^""]*akn-p\b[^>]*>",
            "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "<[^>]+>", " ");
        text = WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"[ \t]+", " ");
        return Regex.Replace(text, @"( ?\n ?)+", "\n").Trim();
    }

    public void Dispose() => _http.Dispose();
}