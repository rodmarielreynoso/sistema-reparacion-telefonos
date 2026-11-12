namespace sistema_reparacion_telefonos.Services;

public interface ISmtpEmailSender
{
    Task SendAsync(
        string recipient,
        string subject,
        string htmlMessage,
        CancellationToken cancellationToken = default);
}
