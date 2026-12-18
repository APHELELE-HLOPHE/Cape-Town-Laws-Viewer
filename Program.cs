using System.Text;
using System.Text.Json;
using SaLawsViewer;

const string PlaceCode = "za-cpt";
const int PageSize = 15;

Console.OutputEncoding = Encoding.UTF8;

var token = Environment.GetEnvironmentVariable("LAWS_AFRICA_TOKEN");

using var client = new LawsAfricaClient(token.Trim());
var today = DateOnly.FromDateTime(DateTime.Today);
List<Law> laws;

try
{
    var downloaded = await client.GetLawsAsync(PlaceCode);

    // Newest commencement (implementation) date first
    laws = downloaded
        .OrderBy(l => l.SortGroup(today))
        .ThenByDescending(l => l.Commencement)
        .ThenByDescending(l => l.Publication)
        .ToList();
}
catch (Exception ex)
{
    return;
}

if (laws.Count == 0)
{
    Console.WriteLine("No laws found.");
    return;
}

int page = 0;
int totalPages = (laws.Count + PageSize - 1) / PageSize;

while (true)
{
    Console.Clear();
    Console.WriteLine($"Laws for {PlaceCode}, newest implemented first");

    for (int i = page * PageSize; i < Math.Min((page + 1) * PageSize, laws.Count); i++)
    {
        var law = laws[i];
        var date = law.Commencement?.ToString("yyyy-MM-dd") ?? "----------";
        Console.WriteLine($"{i + 1,4}. {date}  [{law.Status(today)}]  {law.Title}");
    }

    Console.Write("\n[N]ext  [P]revious  [Q]uit, or type a number to read: ");
    var input = Console.ReadLine()?.Trim().ToLower() ?? "q";

    if (input == "q") break;
    if (input == "n" && page < totalPages - 1) page++;
    else if (input == "p" && page > 0) page--;
    else if (int.TryParse(input, out var number) && number >= 1 && number <= laws.Count)
        await ShowLawAsync(laws[number - 1]);
}

async Task ShowLawAsync(Law law)
{
    Console.Clear();
    Console.WriteLine($"{law.Title}\nPublished: {law.PublicationDate}   Commenced: {law.CommencementDate ?? "unknown"}\n");

    if (law.FrbrUri is null) return;

    try
    {
        var lines = (await client.GetLawTextAsync(law.FrbrUri)).Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            Console.WriteLine(lines[i]);

            if ((i + 1) % 30 == 0)
            {
                Console.Write("Enter for more, Q to go back");
                if (Console.ReadLine()?.Trim().ToLower() == "q") return;
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.Message);
    }

    Console.Write("\nPress Enter to go back.");
    Console.ReadLine();
}