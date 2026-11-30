using System.Net;
using System.Net.Mail;
using Donatin.Domain.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace Donatin.Infrastructure.Services;

// envia e-mail por SMTP (Gmail com "senha de app"). Os dados vêm do .env / App Service:
// Email__User, Email__Password e, se quiser trocar, Email__Host, Email__Port e Email__From
public class SmtpEmailSender : IEmailSender
{
  private readonly IConfiguration _configuration;

  public SmtpEmailSender(IConfiguration configuration)
  {
    _configuration = configuration; // não valida aqui: sem e-mail configurado o login e o cadastro continuam funcionando
  }

  public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
  {
    var user = _configuration["Email:User"];
    var password = _configuration["Email:Password"];
    if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
      throw new InvalidOperationException("Configure 'Email__User' e 'Email__Password' para enviar e-mails.");

    using var message = new MailMessage(_configuration["Email:From"] ?? user, to, subject, htmlBody) { IsBodyHtml = true };
    using var client = new SmtpClient(_configuration["Email:Host"] ?? "smtp.gmail.com", int.Parse(_configuration["Email:Port"] ?? "587"))
    {
      EnableSsl = true,
      Credentials = new NetworkCredential(user, password)
    };

    await client.SendMailAsync(message, cancellationToken);
  }
}
