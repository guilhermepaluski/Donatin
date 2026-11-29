using Donatin.Api.DTOs.AuthDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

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

  // POST /api/auth/forgot-password (RF03)
  [HttpPost("forgot-password")]
  public Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken) => throw new NotImplementedException();

  // POST /api/auth/reset-password (RF03)
  [HttpPost("reset-password")]
  public Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken) => throw new NotImplementedException();
}
