# Render deployment for ASP.NET Core 9

Configure these before deploying. The production startup checks reject missing settings. Use the Docker runtime. The Dockerfile listens on port 8080 and runs as app. Set the Render health check to /ready after the database and ingress are configured. /live checks the process only.

## Environment

| Name | Example | Notes |
|---|---|---|
| ConnectionStrings__Portfolio | Server=tcp:portfolio.database.windows.net,1433;Initial Catalog=Portfolio;User ID=portfolio_app;Password=<secret>;Encrypt=True;TrustServerCertificate=False;Connect Timeout=30 | Required secret. Use the actual remote SQL Server or Azure SQL endpoint and database. |
| Site__BaseUrl | https://manikantportfolio109-2.onrender.com | Required HTTPS origin |
| Storage__Root | /var/data/private | Required absolute directory on the persistent disk |
| DataProtection__CertificatePath | /etc/secrets/portfolio.pem | Required secret file containing the RSA certificate and private key |
| Proxy__KnownProxies__0 | 192.0.2.10 | Required on Render unless a trusted network is configured. Documentation address only. Replace with the verified immediate ingress peer IP. |
| Proxy__KnownNetworks__0 | 192.0.2.0/28 | Alternative for a verified ingress-only range. Documentation range only. |
| ASPNETCORE_ENVIRONMENT | Production | Explicitly recommended. Production is the default. |
| ASPNETCORE_HTTP_PORTS | 8080 | Already set by Docker. If overriding PORT, keep the listener consistent. |
| AllowedHosts | manikantportfolio109-2.onrender.com | Optional host restriction. Include all valid hostnames and check health probes. |

Render supplies RENDER=true. Leave ASPNETCORE_FORWARDEDHEADERS_ENABLED unset. The application trusts one forwarding hop for scheme and client IP. Confirm the immediate peer or ingress-only network with Render for your service. Do not use the public site IP, outbound IPs, arbitrary private ranges or client-supplied headers. Add more trusted entries with __1, __2 as needed. An incorrect peer can cause a redirect loop. Check that the trusted proxy overwrites the headers and forwards the expected client IP for rate limiting.

## SQL Server

Allow network access from the service to SQL Server. Use a separate migration identity to apply the existing Data/Migrations schema to a new database. Back up existing data before migrating. The app does not migrate or seed production automatically. Restore approved content and any matching private asset files. The seed command is development-only. Identity and the portfolio share the database. The runtime account needs access to read and write application and Identity tables, including deleting expired messages.

Run these read-only checks with the runtime identity in the selected database.

```sql
SELECT COUNT(*) AS PublishedProfiles FROM dbo.Items WHERE Kind = 'profile' AND Published IS NOT NULL;
SELECT TOP (0) Id FROM dbo.Messages;
SELECT TOP (0) Id FROM dbo.Jobs;
SELECT TOP (0) Id FROM dbo.AspNetUsers;
```

Exactly one profile must be published. Restore or publish the correct profile if missing and resolve duplicates before going live. SQL error 4060 indicates the database could not be opened. Check the catalog and login mapping. For 18456 check authentication and database access. For 208 check schema and database selection. Use the inner error numbers in the new logs to distinguish these cases.

## Persistent storage and encryption

Mount a Render persistent disk at /var/data. The mounted filesystem must allow the container user app to create /var/data/private and its keys subdirectory. The image sets permissions before mounting. A mount can replace those permissions. Verify the actual mounted ownership and grant only the app user access. Startup probes both directories. Back up uploads and keys. Use one instance with this disk layout.

Generate a unique RSA certificate offline in a protected directory outside the repository. Example for a POSIX shell with OpenSSL follows.

```sh
umask 077
openssl req -x509 -newkey rsa:3072 -sha256 -nodes -days 730 -subj "/CN=PortfolioDataProtection" -keyout key.pem -out cert.pem
cat cert.pem key.pem > portfolio.pem
```

Upload portfolio.pem as a Render secret file named portfolio.pem. Keep an encrypted backup separate from the disk. Never commit or log it. Keep it stable across deployments. Plan certificate rotation with previous certificate decryption support before replacing it. Changing the application discriminator or losing the old keys invalidates existing sessions and tokens. Expect a fresh login on initial cutover.

## Optional features

Both the published settings and the environment feature flag must enable each feature. Leave credentials unset when disabled.

| Variable | Example |
|---|---|
| Features__Email | false |
| Mail__Host | smtp.example.com |
| Mail__Port | 587 |
| Mail__User | notifications@example.com |
| Mail__Password | <SMTP secret> |
| Mail__From | notifications@example.com |
| Mail__To | owner@example.com |
| Features__Ai | false |
| Gemini__ApiKey | <API secret> |
| Gemini__Model | <enabled model ID> |
| Gemini__DailyLimit | 20 |
| Features__Analytics | false |
| Features__Motion | false |
| Privacy__RetentionDays | 90 |
| Storage__Scanner | /usr/bin/clamscan |

The scanner is optional for serving content and required for new PDF approvals. Install and maintain the scanner and definitions separately if needed. The current image does not bundle it.

After deployment check /live, /ready, /, /privacy, /sitemap.xml and /api/v1/home over HTTPS. Verify the next inbox maintenance cycle and restart once to check cookie continuity and uploads.
