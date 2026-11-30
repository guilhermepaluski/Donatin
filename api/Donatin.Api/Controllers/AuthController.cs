using Donatin.Api.DTOs.AuthDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Security.Cryptography;

namespace Donatin.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase // ControllerBase vem do 'Microsoft.AspNetCore.Mvc'
{
  private readonly IUserRepository _userRepository;
  private readonly IPasswordHasher _passwordHasher;
  private readonly ITokenService _tokenService;
  private readonly IEmailSender _emailSender;
  private readonly IConfiguration _configuration;

  // mesma resposta exista ou não a conta: assim ninguém descobre quais e-mails estão cadastrados
  private const string ForgotPasswordMessage = "Se esse e-mail estiver cadastrado, enviamos um link para redefinir a senha.";

  // injeta as interfaces de Services e de Repositories
  public AuthController(IUserRepository userRepository, IPasswordHasher passwordHasher, ITokenService tokenService, IEmailSender emailSender, IConfiguration configuration)
  {
    _userRepository = userRepository;
    _passwordHasher = passwordHasher;
    _tokenService = tokenService;
    _emailSender = emailSender;
    _configuration = configuration;
  }

  // POST /api/auth/register
  [HttpPost("register")]
  public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
  {
    // normaliza o e-mail: sem espaços nas pontas e tudo minúsculo
    var email = request.Email.Trim().ToLowerInvariant();
    if (await _userRepository.GetByEmailAsync(email, cancellationToken) != null)
    {
      return Conflict(new { message = "Este e-mail já está cadastrado." });
    }

    var cnpj = string.IsNullOrWhiteSpace(request.CpfCnpj) ? null : request.CpfCnpj;
    if (cnpj != null && await _userRepository.GetByCpfCnpjAsync(cnpj, cancellationToken) != null)
    {
      return Conflict(new { message = "Este CNPJ já está cadastrado." });
    }

    // criptografa a senha
    var passwordHash = _passwordHasher.HashPassword(request.Password);

    // instancia o Usuario
    var user = new User(
      request.Name,
      cnpj,
      request.BirthDate,
      request.Phone,
      request.Cep,
      request.Street,
      request.Neighborhood,
      request.Number,
      request.Complement,
      request.City,
      request.Uf,
      request.AboutMe,
      request.ProfilePhotoUrl,

      email,           // <-- era request.Email; agora vai o e-mail normalizado
      passwordHash
    );

    // salva no banco de dados
    await _userRepository.AddAsync(user, cancellationToken);

                // gera o token JWT
    var token = _tokenService.GenerateToken(user);

    return Ok(new AuthResponse(token, user.Id, user.Name, user.Email));
  }

  // POST /api/auth/login
  [HttpPost("login")]
  public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
  {
               // busca um usuario criado no banco
    var email = request.Email.Trim().ToLowerInvariant();
    var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
    if (user == null)
    {
      return Unauthorized(new { message = "Credenciais inválidas." } );
    }

                          // valida se a o hash da senha inserida no login é a mesma do hash do banco de dados
    var isPasswordValid = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash);
    if (!isPasswordValid)
    {
      return Unauthorized(new { message = "Credenciais inválidas." } );
    }

                // gera o token de acesso
    var token = _tokenService.GenerateToken(user);

    return Ok(new AuthResponse(token, user.Id, user.Name, user.Email));
  }

  // POST /api/auth/forgot-password (RF03): envia o link de redefinição por e-mail
  [HttpPost("forgot-password")]
  public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
  {
    var email = request.Email.Trim().ToLowerInvariant();
    var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
    if (user == null)
      return Ok(new { message = ForgotPasswordMessage });

    // código aleatório e seguro; no banco vai só o hash (BCrypt), igual à senha
    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    user.StartPasswordReset(_passwordHasher.HashPassword(token));
    await _userRepository.UpdateAsync(user, cancellationToken);

    // o link aponta para o front (a mesma URL liberada no CORS)
    var frontendUrl = (_configuration["Cors:AllowedOrigins:0"] ?? "http://localhost:5173").TrimEnd('/');
    var link = $"{frontendUrl}/reset-password?email={Uri.EscapeDataString(email)}&token={token}";
    var body = $"<p>Olá, {WebUtility.HtmlEncode(user.Name)}!</p>"
             + "<p>Recebemos um pedido para redefinir a sua senha no Donatin. Clique no link abaixo para escolher uma nova senha:</p>"
             + $"<p><a href=\"{link}\">Redefinir minha senha</a></p>"
             + "<p>O link vale por 30 minutos. Se não foi você que pediu, ignore este e-mail: a sua senha continua a mesma.</p>";

    try
    {
      await _emailSender.SendAsync(email, "Donatin - redefinir senha", body, cancellationToken);
    }
    catch (Exception ex) when (ex is InvalidOperationException or System.Net.Mail.SmtpException)
    {
      return StatusCode(503, new { message = "Não foi possível enviar o e-mail agora. Tente novamente mais tarde." });
    }

    return Ok(new { message = ForgotPasswordMessage });
  }

  // POST /api/auth/reset-password (RF03): troca a senha usando o código do link
  [HttpPost("reset-password")]
  public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
  {
    var email = request.Email.Trim().ToLowerInvariant();
    var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

    // conta inexistente, link expirado ou código errado: mesma resposta
    if (user == null || !user.HasValidPasswordReset || !_passwordHasher.VerifyPassword(request.Token, user.PasswordResetTokenHash!))
      return BadRequest(new { message = "Link inválido ou expirado. Peça um novo." });

    user.ResetPassword(_passwordHasher.HashPassword(request.NewPassword));
    await _userRepository.UpdateAsync(user, cancellationToken);

    return Ok(new { message = "Senha alterada. Entre com a nova senha." });
  }
}
