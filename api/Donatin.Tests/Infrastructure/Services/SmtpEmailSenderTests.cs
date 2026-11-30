using Donatin.Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace Donatin.Tests.Infrastructure.Services;

// o envio de verdade precisa do Gmail; aqui só conferimos a configuração
public class SmtpEmailSenderTests
{
  private static IConfiguration Config(Dictionary<string, string?> values) =>
    new ConfigurationBuilder().AddInMemoryCollection(values).Build();

  [Fact]
  public void SemConfiguracao_CriaMesmoAssim() // o login e o cadastro não podem quebrar por falta de e-mail
  {
    Assert.NotNull(new SmtpEmailSender(Config([])));
  }

  [Fact]
  public async Task SendAsync_SemUsuarioOuSenha_LancaExcecaoComMensagemClara()
  {
    var sender = new SmtpEmailSender(Config(new() { ["Email:User"] = "donatin@gmail.com" }));

    var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync("maria@email.com", "Assunto", "<p>oi</p>"));

    Assert.Contains("Email__User", ex.Message);
    Assert.Contains("Email__Password", ex.Message);
  }
}
