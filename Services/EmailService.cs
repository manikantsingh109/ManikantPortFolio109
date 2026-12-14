using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;

namespace ManikantPortFolio.Services;

public class EmailService(IConfiguration config) : IEmailService
{
    public async Task Send(CancellationToken token)
    {
        using var client = new SmtpClient(config["Mail:Host"], config.GetValue("Mail:Port", 587))
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(config["Mail:User"], config["Mail:Password"]),
        };
        using var msg = new MailMessage(
            config["Mail:From"]!,
            config["Mail:To"]!,
            "New portfolio enquiry",
            "A new message is available in your private portfolio inbox."
        );
        await client.SendMailAsync(msg, token);
    }
}
