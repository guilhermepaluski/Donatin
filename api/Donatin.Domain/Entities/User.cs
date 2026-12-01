namespace Donatin.Domain.Entities;

public class User
{
  public Guid Id { get; private set; }
  public string Name { get; private set; } = string.Empty;
  public string? CpfCnpj { get; private set; }
  public DateOnly? BirthDate { get; private set; }
  public string Phone { get; private set; } = string.Empty;
  public string? Cep { get; private set; }
  public string? Street { get; private set; }
  public string? Neighborhood { get; private set; }
  public string? Number { get; private set; }
  public string? Complement { get; private set; }
  public string City { get; private set; } = string.Empty;
  public string Uf { get; private set; } = string.Empty;  
  public string? AboutMe { get; private set; } = string.Empty;
  public string? ProfilePhotoUrl { get; private set; } = string.Empty;
  public string Email { get; private set; } = string.Empty;
  public string PasswordHash { get; private set; } = string.Empty;
  public bool ShowAddressPublicly { get; private set; }

  // recuperação de senha (RF03): só o hash do código do link é guardado, e ele vale por 30 minutos
  public string? PasswordResetTokenHash { get; private set; }
  public DateTime? PasswordResetExpiresAt { get; private set; }
  public static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromMinutes(30);
  public DateTime CreatedAt { get; private set; }

  // Propriedade calculada
  public bool IsInstitution => !string.IsNullOrWhiteSpace(CpfCnpj);
  public bool HasValidPasswordReset => PasswordResetTokenHash != null && PasswordResetExpiresAt > DateTime.UtcNow;

  // Construtor privado para o EF Core / ORM
  private User()
  { }

  public User(string name, string? cpfCnpj, DateOnly? birthDate, string phone, string? cep, string? street, string? neighborhood, string? number, string? complement, string city, string uf, string? aboutMe, string? profilePhotoUrl, string email, string passwordHash)
  {
    Id = Guid.NewGuid();
    Name = name;
    CpfCnpj = cpfCnpj;
    BirthDate = birthDate;
    Phone = phone;
    Cep = IsInstitution ? cep : null;
    Street = IsInstitution ? street : null;
    Neighborhood = IsInstitution ? neighborhood : null;
    Number = IsInstitution ? number : null;
    Complement = IsInstitution ? complement : null;
    City = city;
    Uf = uf;
    AboutMe = aboutMe;
    ProfilePhotoUrl = string.IsNullOrWhiteSpace(profilePhotoUrl) ? null : profilePhotoUrl.Trim();
    Email = email;
    PasswordHash = passwordHash;
    CreatedAt = DateTime.UtcNow;
  }

  public void UpdateProfile(string name, string phone, string? cep, string? street, string? neighborhood, string? number, string? complement, string city, string uf, string? aboutMe, string? profilePhotoUrl)
  {
    ValidateName(name);
    ValidatePhone(phone);

    Name = name;
    Phone = phone;
    Cep = IsInstitution ? cep : null;
    Street = IsInstitution ? street : null;
    Neighborhood = IsInstitution ? neighborhood : null;
    Number = IsInstitution ? number : null;
    Complement = IsInstitution ? complement : null;
    City = city;
    Uf = uf;
    AboutMe = aboutMe;
    ProfilePhotoUrl = string.IsNullOrWhiteSpace(profilePhotoUrl) ? null : profilePhotoUrl.Trim();
  }

  // RF03: guarda o hash do código enviado por e-mail (um pedido novo substitui o anterior)
  public void StartPasswordReset(string tokenHash)
  {
    PasswordResetTokenHash = tokenHash;
    PasswordResetExpiresAt = DateTime.UtcNow.Add(PasswordResetLifetime);
  }

  // RF03: troca a senha e apaga o código, para o link não ser usado de novo
  public void ResetPassword(string newPasswordHash)
  {
    if (!HasValidPasswordReset)
      throw new InvalidOperationException("Link inválido ou expirado. Peça um novo.");

    PasswordHash = newPasswordHash;
    PasswordResetTokenHash = null;
    PasswordResetExpiresAt = null;
  }

  // método chamado em CampaignsController.cs
  public bool HasCompleteAddress =>
  !string.IsNullOrWhiteSpace(Cep) &&
  !string.IsNullOrWhiteSpace(Street) &&
  !string.IsNullOrWhiteSpace(Neighborhood) &&
  !string.IsNullOrWhiteSpace(Number);

  private static void ValidateName(string name)
  {
    if (string.IsNullOrWhiteSpace(name))
    {
      throw new ArgumentException("O nome deve ser preenchido.", nameof(name));
    }
  }

  private static void ValidatePhone(string phone)
  {
    if (string.IsNullOrWhiteSpace(phone))
    {
      throw new ArgumentException("O telefone deve ser preenchido.", nameof(phone));
    }
  }
}