using Donatin.Domain.Common;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Infrastructure.Repositories;

public class AdvertisementRepository : IAdvertisementRepository
{
  private readonly AppDbContext _context;

  public AdvertisementRepository(AppDbContext context)
  {
    _context = context;
  }

  // o dono vem junto: nome e cidade aparecem no card do anúncio
  private IQueryable<Advertisement> WithOwner() => _context.Advertisements.Include(l => l.User);

  public async Task<Advertisement?> GetAdvertisementByIdAsync(Guid id) =>
    await WithOwner().FirstOrDefaultAsync(l => l.Id == id);

  public async Task<IEnumerable<Advertisement>> GetAdvertisementByUserIdAsync(Guid userId) =>
    await WithOwner()
      .Where(l => l.UserId == userId)
      .OrderByDescending(l => l.CreatedAt)
      .ToListAsync();

  public Task<PagedResult<Advertisement>> SearchAvailablePageAsync(CampaignCategory? category, string? keyword, int page, int pageSize)
  {
    throw new NotImplementedException();
  }

  public async Task AddAsync(Advertisement advertisement)
  {
    await _context.Advertisements.AddAsync(advertisement);
    await _context.SaveChangesAsync();
  }

  public async Task UpdateAsync(Advertisement advertisement)
  {
    _context.Advertisements.Update(advertisement);
    await _context.SaveChangesAsync();
  }
}
