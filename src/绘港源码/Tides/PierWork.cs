using System.Text.Json;

namespace PetNest.Tides;

public static class PierWork
{
    public sealed record Entry(string Id,string Tip,string[] Trial,ShiftJournal.Note[] Notes,bool Late);

    public static readonly IReadOnlyDictionary<string,Entry> Names=Read();

    public static bool Late(string id)=>Names.TryGetValue(id,out var job)?job.Late:
        id is "clerk" or "kitchen_help" or "archive" or "review" or "duet" or "radio" or "stars" or "audit" or "fix";

    static Dictionary<string,Entry> Read()
    {
        using var stream=typeof(PierWork).Assembly.GetManifestResourceStream("PierJobs.json")!;
        using var data=JsonDocument.Parse(stream);
        return data.RootElement.GetProperty("jobs").Deserialize<Entry[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!
            .ToDictionary(p=>p.Id);
    }
}
