namespace ManikantPortFolio.Services;

public interface IContactService
{
    Task<IResult> Submit(Contact input);
}

public class ContactService(
    IContactRepository repository,
    ISiteService site,
    IEmailService email,
    IConfiguration config,
    ILogger<ContactService> logger
) : IContactService
{
    public async Task<IResult> Submit(Contact input)
    {
        var f = (await site.Home()).Features;
        var message = input.Parse(f.Retention);
        if (message == null)
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    { "contact", ["Check name, email, subject, message and request ID."] },
                }
            );
        var reference = await repository.Receive(message);
        if (f.Email && SiteService.EmailConfigured(config))
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await email.Send(timeout.Token);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Notification delivery failed");
            }
        }
        return Results.Json(new { reference }, statusCode: 201);
    }
}
