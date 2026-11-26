using EbWeb.Models.Common.Services.Application;
using Microsoft.Extensions.Options;
using System.Net.Mail;

public class EmailService : IEmailService
{
    private readonly SmtpOptions _smtpOptions;

    public EmailService(IOptions<SmtpOptions> smtpOptions)
    {
        _smtpOptions = smtpOptions.Value;
    }

    public async Task SendAsync(IEnumerable<string> destinatari, string oggetto, string corpo, bool isHtml = false)
    {
        using var message = new MailMessage();

        message.From = new MailAddress(_smtpOptions.From);

        foreach (var destinatario in destinatari)
        {
            message.To.Add(destinatario);
        }

        message.Subject = oggetto;
        message.Body = corpo;
        message.IsBodyHtml = isHtml;

        using var client = new SmtpClient(
            _smtpOptions.Host,
            _smtpOptions.Port);

            await client.SendMailAsync(message);
    }
}