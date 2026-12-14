using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Data.SqlClient;

namespace ManikantPortFolio.Extensions;

internal static class Deployment
{
    public static void ConfigureDeployment(this WebApplicationBuilder builder)
    {
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        var config = builder.Configuration;
        if (builder.Environment.IsDevelopment())
            return;

        var render = string.Equals(config["RENDER"], "true", StringComparison.OrdinalIgnoreCase);
        var connection = config.GetConnectionString("Portfolio");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Configure ConnectionStrings__Portfolio for SQL Server.");
        SqlConnectionStringBuilder sql;
        try
        {
            sql = new(connection);
        }
        catch (ArgumentException)
        {
            // Parser errors can include the supplied connection string.
            throw new InvalidOperationException("Invalid SQL Server syntax in ConnectionStrings__Portfolio.");
        }
        var server = sql.DataSource.Trim().ToLowerInvariant();
        if (server.StartsWith("tcp:"))
            server = server[4..].Trim();
        var host = server.Split(',', '\\')[0].Trim('[', ']');
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sql.InitialCatalog)
            || (render && (host is "." or "(local)" or "(localdb)" or "localhost"
                || IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip))))
            throw new InvalidOperationException("ConnectionStrings__Portfolio requires a SQL Server host and database. Render requires a remote host.");

        if (!Uri.TryCreate(config["Site:BaseUrl"], UriKind.Absolute, out var site)
            || site.Scheme != Uri.UriSchemeHttps || site.UserInfo.Length != 0)
            throw new InvalidOperationException("Configure Site__BaseUrl with your public HTTPS URL.");

        var root = config["Storage:Root"];
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
            throw new InvalidOperationException("Storage__Root must be an absolute private directory.");
        root = Path.GetFullPath(root);
        var webRoot = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
        if (root.StartsWith(Path.GetFullPath(webRoot), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Storage__Root must be outside wwwroot.");

        var certPath = config["DataProtection:CertificatePath"];
        if (string.IsNullOrWhiteSpace(certPath))
            throw new InvalidOperationException("Set DataProtection__CertificatePath to a private RSA PEM secret file.");
        var certificate = X509Certificate2.CreateFromPemFile(certPath);
        using var rsa = certificate.GetRSAPrivateKey();
        if (rsa == null)
            throw new InvalidOperationException("Data Protection requires an RSA private key.");
        var keys = Directory.CreateDirectory(Path.Combine(root, "keys"));
        foreach (var directory in new[] { root, keys.FullName })
        {
            using var probe = new FileStream(Path.Combine(directory, Path.GetRandomFileName()),
                FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            probe.WriteByte(0);
        }
        builder.Services.AddDataProtection()
            .SetApplicationName("ManikantPortFolio")
            .PersistKeysToFileSystem(keys)
            .ProtectKeysWithCertificate(certificate);

        if (builder.WebHost.GetSetting("forwardedHeaders_enabled")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
            throw new InvalidOperationException("Unset ASPNETCORE_FORWARDEDHEADERS_ENABLED. Configure trusted peers explicitly.");
        var proxies = config.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [];
        var networks = config.GetSection("Proxy:KnownNetworks").Get<string[]>() ?? [];
        if (render && proxies.Length == 0 && networks.Length == 0)
            throw new InvalidOperationException("Set Proxy__KnownProxies__0 to the trusted ingress peer IP.");
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            if (proxies.Length + networks.Length > 0)
            {
                options.KnownProxies.Clear();
                options.KnownNetworks.Clear();
            }
            foreach (var proxy in proxies)
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            foreach (var network in networks)
            {
                var cidr = System.Net.IPNetwork.Parse(network);
                if (cidr.PrefixLength == 0)
                    throw new InvalidOperationException("A trusted proxy network cannot cover all addresses.");
                options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(
                    cidr.BaseAddress, cidr.PrefixLength));
            }
        });
        builder.Services.AddHttpsRedirection(options => options.HttpsPort = 443);
    }
}
