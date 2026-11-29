using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Infrastructure.Data;

namespace Donatin.Infrastructure.Repositories;

public class ItemRequestRepository : IItemRequestRepository
{
  private readonly AppDbContext _context;

  public ItemRequestRepository(AppDbContext context)
  {
    _context = context;
  }

  public Task<ItemRequest?> GetRequestByIdAsync(Guid id) => throw new NotImplementedException();

  public Task<IEnumerable<ItemRequest>> GetRequestByUserIdAsync(Guid userId) => throw new NotImplementedException();

  public Task<IEnumerable<ItemRequest>> GetRequestByAdvertisementIdAsync(Guid advertisementId) => throw new NotImplementedException();

  public Task AddWithScheduleAsync(ItemRequest request, Schedule schedule) => throw new NotImplementedException();

  public Task SaveChangesAsync() => throw new NotImplementedException();
}
