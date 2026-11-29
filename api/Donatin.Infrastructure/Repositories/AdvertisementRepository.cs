using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Infrastructure.Data;

namespace Donatin.Infrastructure.Repositories;

public class AdvertisementRepository : IAdvertisementRepository
{
  private readonly AppDbContext _context;

  public AdvertisementRepository(AppDbContext context)
  {
    _context = context;
  }

  public Task<Advertisement?> GetAdvertisementByIdAsync(Guid id) => throw new NotImplementedException();

  public Task<IEnumerable<Advertisement>> GetAdvertisementByUserIdAsync(Guid userId) => throw new NotImplementedException();

  public Task<IEnumerable<Advertisement>> SearchAvailableAsync(CampaignCategory? category, string? keyword)
  {
    throw new NotImplementedException();
  }

  public Task AddAsync(Advertisement advertisement)
  {
    throw new NotImplementedException();
  }

  public Task UpdateAsync(Advertisement advertisement)
  {
    throw new NotImplementedException();
  }
}
