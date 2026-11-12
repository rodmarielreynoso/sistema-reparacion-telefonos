using System.Net;
using System.Net.Mail;

namespace sistema_reparacion_telefonos.Services;

public sealed class SmtpEmailSender(IConfiguration configuration) : ISmtpEmailSender
{
    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlMessage,
        CancellationToken cancellationToken = default)
    {
        var host = configuration["Smtp:Host"];
        var fromAddress = configuration["Smtp:FromAddress"];
        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(fromAddress))
        {
            throw new InvalidOperationException(
                "Configura Smtp:Host y Smtp:FromAddress para enviar correos.");
        }

        var port = configuration.GetValue<int?>("Smtp:Port") ?? 587;
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = configuration.GetValue<bool?>("Smtp:EnableSsl") ?? true
        };

        var username = configuration["Smtp:Username"];
        var password = configuration["Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        using var message = new MailMessage
        {
            From = new MailAddress(fromAddress),
            Subject = subject,
            Body = htmlMessage,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(recipient));

        await client.SendMailAsync(message, cancellationToken);
    }
}
