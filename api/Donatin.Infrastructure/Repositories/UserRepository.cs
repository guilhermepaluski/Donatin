using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
  private readonly AppDbContext _context;
  public UserRepository(AppDbContext context)
  {
    _context = context; // Armazena a referência do DbContext
  }

  public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
  {
    return await _context.Users
      .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
  }

  // Método que busca um usuário no PostgreSQL usando o e-mail digitado no Login/Cadastro
  public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
  {
    return await _context.Users
      .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
  }

  public async Task<User?> GetByCpfCnpjAsync(string cpfCnpj, CancellationToken cancellationToken = default)
  {
    return await _context.Users
      .FirstOrDefaultAsync(u => u.CpfCnpj == cpfCnpj, cancellationToken);
  }

  // RF13: lista de instituições (quem tem CNPJ), filtrando por nome, cidade ou bairro
  public async Task<IEnumerable<User>> GetInstitutionsAsync(string? keyword, CancellationToken cancellationToken = default)
  {
    // IsInstitution é calculada (não é coluna), então o filtro usa o CNPJ direto
    var query = _context.Users.Where(u => u.CpfCnpj != null && u.CpfCnpj != "");

    if (!string.IsNullOrEmpty(keyword))
    {
      var lowerKeyword = keyword.ToLower();
      query = query.Where(u => u.Name.ToLower().Contains(lowerKeyword) ||
                               u.City.ToLower().Contains(lowerKeyword) ||
                               (u.Neighborhood != null && u.Neighborhood.ToLower().Contains(lowerKeyword)));
    }

    return await query.ToListAsync(cancellationToken);
  }

  // Método que adiciona o novo usuário na tabela e salva no banco de dados de forma assíncrona
  public async Task AddAsync(User user, CancellationToken cancellationToken = default)
  {
    await _context.Users.AddAsync(user, cancellationToken); // Marca o objeto para ser inserido
    await _context.SaveChangesAsync(cancellationToken);     // Executa o SQL "INSERT INTO Users..."
  }

  public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
  {
    _context.Users.Update(user);                        // Marca o objeto para ser atualizado
    await _context.SaveChangesAsync(cancellationToken); // Executa o SQL "INSERT INTO Users..."
  }
}