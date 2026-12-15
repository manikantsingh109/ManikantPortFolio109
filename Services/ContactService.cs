namespace ManikantPortFolio.Services;

public interface IContactService
{
    Task<IResult> Submit(Contact input);
}

public class ContactService(IContactRepository repository, ISiteService site) : IContactService
{
    public async Task<IResult> Submit(Contact input)
    {
        var f = (await site.Home()).Features;
        var message = input.Parse(f.Retention, f.Email);
        return message == null
            ? Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    { "contact", ["Check name, email, subject, message and request ID."] },
                }
            )
            : Results.Json(new { reference = await repository.Receive(message) }, statusCode: 201);
    }
}
