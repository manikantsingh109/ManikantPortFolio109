namespace ManikantPortFolio.Repositories;

public class DemoRepository(IWebHostEnvironment environment) : IPublicRepository
{
    private Task<List<Content>>? data;

    public Task<List<Content>> Published() => data ??= Read();

    public async Task<bool> Ready() => (await Published()).Count > 0;

    private async Task<List<Content>> Read()
    {
        var file = Path.Combine(environment.ContentRootPath, "..", "content", "public.json");
        var source = JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsObject();
        var rows = new List<Content>();
        foreach (var entry in source)
        {
            IEnumerable<JsonNode?> items = entry.Value is JsonArray list ? list : new JsonNode?[] { entry.Value };
            foreach (var item in items)
                if (item != null)
                    rows.Add(
                        new Content
                        {
                            Kind = entry.Key,
                            SeedKey = rows.Count.ToString(),
                            Published = item.ToJsonString(),
                        }
                    );
        }
        return rows;
    }
}

