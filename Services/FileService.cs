using System.Diagnostics;
using SkiaSharp;

namespace ManikantPortFolio.Services;

public interface IFileService
{
    Task<IResult> Upload(HttpContext ctx);
    Task<IResult> Approve(Guid id, HttpContext ctx);
    Task<IResult> Serve(Guid? id);
}

public class FileService(
    IGenericRepository<Asset> assets,
    IAdminRepository repo,
    IConfiguration config,
    IWebHostEnvironment env
) : IFileService
{
    const int MB = 1024 * 1024;

    string FileName(Guid id)
    {
        string root = Path.GetFullPath(
            config["Storage:Root"] ?? Path.Combine(env.ContentRootPath, "private")
        );
        if (
            root.StartsWith(
                Path.GetFullPath(env.WebRootPath ?? "wwwroot"),
                StringComparison.OrdinalIgnoreCase
            )
        )
            throw new InvalidOperationException("Private storage required");

        return Path.Combine(root, id.ToString("N"));
    }

    public async Task<IResult> Upload(HttpContext ctx)
    {
        var req = ctx.Request;
        if (req.ContentLength > 6 * MB)
            return Results.StatusCode(413);
        if (!req.HasFormContentType)
            return Results.StatusCode(415);
        var form = await req.ReadFormAsync();
        var f = form.Files.FirstOrDefault();
        if (f == null || f.Length == 0)
            return Results.BadRequest();
        bool pdf = f.ContentType == "application/pdf";
        if (f.Length > (pdf ? 5 : 2) * MB)
            return Results.StatusCode(413);
        var alt = form["alt"].ToString().Trim();
        if (alt.Length > 250 || !pdf && alt == "")
            return Results.BadRequest();
        using var ms = new MemoryStream();
        await f.CopyToAsync(ms);
        var bytes = ms.ToArray();
        if (pdf)
        {
            if (!bytes.AsSpan().StartsWith("%PDF-"u8) || bytes.AsSpan().IndexOf("%%EOF"u8) < 0)
                return Results.StatusCode(415);
        }
        else
        {
            using var codec = SKCodec.Create(new MemoryStream(bytes));
            if (
                codec == null
                || codec.EncodedFormat
                    is not (
                        SKEncodedImageFormat.Jpeg
                        or SKEncodedImageFormat.Png
                        or SKEncodedImageFormat.Webp
                    )
                || codec.Info.Width > 4096
                || codec.Info.Height > 4096
            )
                return Results.StatusCode(415);
            using var bitmap = SKBitmap.Decode(codec);
            if (bitmap == null)
                return Results.StatusCode(415);
            using var encoded = bitmap.Encode(SKEncodedImageFormat.Webp, 88);
            bytes = encoded.ToArray();
            if (bytes.Length > 2 * MB)
                return Results.StatusCode(413);
        }
        var asset = new Asset
        {
            Mime = pdf ? "application/pdf" : "image/webp",
            Alt = alt,
            Bytes = bytes.Length,
        };
        Directory.CreateDirectory(Path.GetDirectoryName(FileName(asset.Id))!);
        await File.WriteAllBytesAsync(FileName(asset.Id), bytes);
        assets.Add(asset);
        await repo.CommitAsync();
        return Results.Ok(
            new AssetItem(asset.Id, asset.Mime, asset.Alt, asset.Approved, asset.Bytes)
        );
    }

    public async Task<IResult> Approve(Guid id, HttpContext ctx)
    {
        var a = await assets.FindAsync(id);
        if (a == null)
            return Results.NotFound();
        if (a.Mime == "application/pdf")
        {
            var scanner = config["Storage:Scanner"];
            if (string.IsNullOrWhiteSpace(scanner))
            {
                if (!env.IsDevelopment())
                    return Results.StatusCode(503);
            }
            else
            {
                using var proc = Process.Start(
                    new ProcessStartInfo(scanner)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        ArgumentList = { "--no-summary", FileName(id) },
                    }
                );
                if (proc == null)
                    return Results.StatusCode(503);
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                try
                {
                    await proc.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    proc.Kill();
                    return Results.StatusCode(503);
                }
                if (proc.ExitCode != 0)
                    return Results.StatusCode(415);
            }
        }
        a.Approved = true;
        await repo.CommitAsync();
        return Results.Ok(new AssetItem(a.Id, a.Mime, a.Alt, a.Approved, a.Bytes));
    }

    public async Task<IResult> Serve(Guid? id)
    {
        bool pdf = id == null;
        if (pdf)
            id = await repo.Resume();
        else if (!await repo.Linked(id!.Value))
            return Results.NotFound();
        if (id == null)
            return Results.NotFound();
        var a = await assets.FindAsync(id.Value);
        if (a?.Approved != true || !File.Exists(FileName(a.Id)))
            return Results.NotFound();
        return Results.File(FileName(a.Id), a.Mime, pdf ? "Manikant-Singh-CV.pdf" : null);
    }
}
