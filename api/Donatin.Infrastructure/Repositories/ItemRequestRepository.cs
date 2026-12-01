using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Infrastructure.Repositories;

public class ItemRequestRepository : IItemRequestRepository
{
  private readonly AppDbContext _context;

  public ItemRequestRepository(AppDbContext context)
  {
    _context = context;
  }

  // carrega tudo que o DTO precisa: quem pediu, o anúncio (com o dono) e o agendamento
  private IQueryable<ItemRequest> WithDetails() =>
    _context.ItemRequests
      .Include(r => r.User)
      .Include(r => r.Advertisement).ThenInclude(l => l!.User)
      .Include(r => r.Schedule);

  public async Task<ItemRequest?> GetRequestByIdAsync(Guid id) =>
    await WithDetails().FirstOrDefaultAsync(r => r.Id == id);

  public async Task<IEnumerable<ItemRequest>> GetRequestByUserIdAsync(Guid userId) =>
    await WithDetails()
      .Where(r => r.UserId == userId)
      .OrderByDescending(r => r.RequestedAt)
      .ToListAsync();

  public async Task<IEnumerable<ItemRequest>> GetRequestByAdvertisementIdAsync(Guid advertisementId) =>
    await WithDetails()
      .Where(r => r.AdvertisementId == advertisementId)
      .OrderByDescending(r => r.RequestedAt)
      .ToListAsync();

  public async Task AddWithScheduleAsync(ItemRequest request, Schedule schedule)
  {
    await _context.ItemRequests.AddAsync(request);
    await _context.Schedules.AddAsync(schedule);
    await _context.SaveChangesAsync();
  }

  public async Task SaveChangesAsync()
  {
    await _context.SaveChangesAsync();
  }
}
