using Donatin.Api.Controllers;
using Donatin.Api.DTOs.AuthDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Domain.Interfaces.Services;
using Donatin.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Donatin.Tests.Controllers;

public class AuthControllerTests
{
  private readonly Mock<IUserRepository> _users = new();
  private readonly Mock<IPasswordHasher> _hasher = new();
  private readonly Mock<ITokenService> _tokens = new();
  private readonly Mock<IEmailSender> _email = new();
  private readonly IConfiguration _config = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = "https://donatin.app/" })
    .Build();

  public AuthControllerTests()
  {
    // comportamento padrão dos dublês: "hash" previsível e um token fixo
    _hasher.Setup(h => h.HashPassword(It.IsAny<string>())).Returns<string>(p => "hash:" + p);
    _tokens.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("token-falso");
  }

  private AuthController Controller() => new(_users.Object, _hasher.Object, _tokens.Object, _email.Object, _config);

  private static RegisterRequest Register(string email = "maria@email.com", string? cnpj = null) =>
    new("Maria", cnpj, null, "(47) 99999-9999", null, null, null, null, null,
        "Joinville", "SC", null, null, email, "Senha@123");

  // ---------- POST /auth/register ----------

  [Fact]
  public async Task Register_DadosValidos_SalvaComSenhaCriptografadaERetornaToken()
  {
    var result = await Controller().Register(Register(), CancellationToken.None);

    var response = Assert.IsType<AuthResponse>(Assert.IsType<OkObjectResult>(result).Value);
    Assert.Equal("token-falso", response.Token);
    _users.Verify(r => r.AddAsync(It.Is<User>(u => u.PasswordHash == "hash:Senha@123"), It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task Register_NormalizaOEmail()
  {
    await Controller().Register(Register(email: "  Maria@Email.COM "), CancellationToken.None);

    _users.Verify(r => r.AddAsync(It.Is<User>(u => u.Email == "maria@email.com"), It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task Register_CnpjEmBranco_CadastraComoPessoaFisica()
  {
    await Controller().Register(Register(cnpj: "   "), CancellationToken.None);

    _users.Verify(r => r.AddAsync(It.Is<User>(u => u.CpfCnpj == null && !u.IsInstitution), It.IsAny<CancellationToken>()), Times.Once);
    _users.Verify(r => r.GetByCpfCnpjAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task Register_EmailJaCadastrado_RetornaConflict()
  {
    _users.Setup(r => r.GetByEmailAsync("maria@email.com", It.IsAny<CancellationToken>())).ReturnsAsync(TestData.User());

    var result = await Controller().Register(Register(), CancellationToken.None);

    Assert.IsType<ConflictObjectResult>(result);
    _users.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task Register_CnpjJaCadastrado_RetornaConflict()
  {
    const string cnpj = "12345678000199";
    _users.Setup(r => r.GetByCpfCnpjAsync(cnpj, It.IsAny<CancellationToken>())).ReturnsAsync(TestData.User(cnpj));

    var result = await Controller().Register(Register(cnpj: cnpj), CancellationToken.None);

    Assert.IsType<ConflictObjectResult>(result);
  }

  // ---------- POST /auth/login ----------

  [Fact]
  public async Task Login_CredenciaisCorretas_RetornaToken()
  {
    var user = TestData.User();
    _users.Setup(r => r.GetByEmailAsync("maria@email.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
    _hasher.Setup(h => h.VerifyPassword("Senha@123", user.PasswordHash)).Returns(true);

    var result = await Controller().Login(new LoginRequest(" MARIA@email.com", "Senha@123"), CancellationToken.None);

    var response = Assert.IsType<AuthResponse>(Assert.IsType<OkObjectResult>(result).Value);
    Assert.Equal(user.Id, response.UserId);
    Assert.Equal("token-falso", response.Token);
  }

  [Fact]
  public async Task Login_EmailInexistente_RetornaUnauthorized()
  {
    var result = await Controller().Login(new LoginRequest("ninguem@email.com", "Senha@123"), CancellationToken.None);

    Assert.IsType<UnauthorizedObjectResult>(result);
  }

  [Fact]
  public async Task Login_SenhaErrada_RetornaUnauthorizedSemGerarToken()
  {
    _users.Setup(r => r.GetByEmailAsync("maria@email.com", It.IsAny<CancellationToken>())).ReturnsAsync(TestData.User());
    _hasher.Setup(h => h.VerifyPassword(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

    var result = await Controller().Login(new LoginRequest("maria@email.com", "errada"), CancellationToken.None);

    Assert.IsType<UnauthorizedObjectResult>(result);
    _tokens.Verify(t => t.GenerateToken(It.IsAny<User>()), Times.Never);
  }

  // ---------- POST /auth/forgot-password e /auth/reset-password (RF03) ----------

  private User ExistingUser()
  {
    var user = TestData.User(); // maria@email.com
    _users.Setup(r => r.GetByEmailAsync("maria@email.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
    return user;
  }

  private static string MessageOf(IActionResult result) =>
    ((ObjectResult)result).Value!.GetType().GetProperty("message")!.GetValue(((ObjectResult)result).Value)!.ToString()!;

  [Fact]
  public async Task ForgotPassword_ContaExistente_GuardaOHashDoCodigoEEnviaOLink()
  {
    var user = ExistingUser();
    string? body = null;
    _email.Setup(e => e.SendAsync("maria@email.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Callback<string, string, string, CancellationToken>((_, _, html, _) => body = html);

    var result = await Controller().ForgotPassword(new ForgotPasswordRequest(" Maria@Email.com "), CancellationToken.None);

    Assert.IsType<OkObjectResult>(result);
    Assert.StartsWith("hash:", user.PasswordResetTokenHash); // no banco vai só o hash do código
    Assert.True(user.HasValidPasswordReset);
    Assert.Contains("https://donatin.app/reset-password?email=maria%40email.com&token=", body);
    Assert.Contains(user.PasswordResetTokenHash!["hash:".Length..], body); // o código do link é o que foi "criptografado"
    _users.Verify(r => r.UpdateAsync(user, It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task ForgotPassword_ContaInexistente_RespondeIgualENaoEnviaEmail()
  {
    var result = await Controller().ForgotPassword(new ForgotPasswordRequest("ninguem@email.com"), CancellationToken.None);

    Assert.IsType<OkObjectResult>(result);
    Assert.Equal("Se esse e-mail estiver cadastrado, enviamos um link para redefinir a senha.", MessageOf(result));
    _email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task ForgotPassword_FalhaNoEnvio_Retorna503()
  {
    ExistingUser();
    _email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ThrowsAsync(new InvalidOperationException("sem configuração"));

    var result = await Controller().ForgotPassword(new ForgotPasswordRequest("maria@email.com"), CancellationToken.None);

    Assert.Equal(503, Assert.IsType<ObjectResult>(result).StatusCode);
  }

  [Fact]
  public async Task ResetPassword_CodigoCerto_TrocaASenhaEInvalidaOLink()
  {
    var user = ExistingUser();
    user.StartPasswordReset("hash-do-codigo");
    _hasher.Setup(h => h.VerifyPassword("codigo", "hash-do-codigo")).Returns(true);

    var result = await Controller().ResetPassword(new ResetPasswordRequest("maria@email.com", "codigo", "NovaSenha@1"), CancellationToken.None);

    Assert.IsType<OkObjectResult>(result);
    Assert.Equal("hash:NovaSenha@1", user.PasswordHash);
    Assert.Null(user.PasswordResetTokenHash); // o mesmo link não funciona de novo
    _users.Verify(r => r.UpdateAsync(user, It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task ResetPassword_CodigoErrado_RetornaBadRequest()
  {
    var user = ExistingUser();
    user.StartPasswordReset("hash-do-codigo");
    _hasher.Setup(h => h.VerifyPassword("outro", "hash-do-codigo")).Returns(false);

    var result = await Controller().ResetPassword(new ResetPasswordRequest("maria@email.com", "outro", "NovaSenha@1"), CancellationToken.None);

    Assert.Equal("Link inválido ou expirado. Peça um novo.", MessageOf(Assert.IsType<BadRequestObjectResult>(result)));
    Assert.Equal("hash", user.PasswordHash);
  }

  [Fact]
  public async Task ResetPassword_LinkExpirado_RetornaBadRequest()
  {
    var user = ExistingUser();
    user.StartPasswordReset("hash-do-codigo");
    TestData.SetPrivate(user, "PasswordResetExpiresAt", DateTime.UtcNow.AddMinutes(-1));
    _hasher.Setup(h => h.VerifyPassword("codigo", "hash-do-codigo")).Returns(true);

    var result = await Controller().ResetPassword(new ResetPasswordRequest("maria@email.com", "codigo", "NovaSenha@1"), CancellationToken.None);

    Assert.IsType<BadRequestObjectResult>(result);
    _users.Verify(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task ResetPassword_SemPedidoOuContaInexistente_RetornaBadRequest()
  {
    ExistingUser(); // nunca pediu para redefinir

    Assert.IsType<BadRequestObjectResult>(await Controller().ResetPassword(new ResetPasswordRequest("maria@email.com", "codigo", "NovaSenha@1"), CancellationToken.None));
    Assert.IsType<BadRequestObjectResult>(await Controller().ResetPassword(new ResetPasswordRequest("ninguem@email.com", "codigo", "NovaSenha@1"), CancellationToken.None));
  }
}
