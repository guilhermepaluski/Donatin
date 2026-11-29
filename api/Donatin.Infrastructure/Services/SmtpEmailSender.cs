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

  public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
