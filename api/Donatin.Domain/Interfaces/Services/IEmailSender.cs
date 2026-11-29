namespace Donatin.Domain.Interfaces.Services;

// envia e-mails por um serviço externo (Gmail/SMTP) — usado na recuperação de senha (RF03)
public interface IEmailSender
{
  Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
