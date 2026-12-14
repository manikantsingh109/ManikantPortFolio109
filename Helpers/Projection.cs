using System.Text.Json;

namespace ManikantPortFolio.Helpers;

public static class Projection
{
    public static T[] Read<T>(IEnumerable<Content> rows) =>
        rows.Select(c => JsonNode.Parse(c.Published!)!.AsObject())
            .OrderBy(j => j["displayOrder"]?.GetValue<int>() ?? 0)
            .Select(j => Editorial.ProjectPublic(rows.First().Kind, j))
            .OfType<JsonObject>()
            .Select(j => j.Deserialize<T>(JsonSerializerOptions.Web)!)
            .ToArray();
}
