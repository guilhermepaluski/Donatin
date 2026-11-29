using Donatin.Domain.Entities;

namespace Donatin.Domain.Interfaces.Repositories;

public interface IItemRequestRepository
{
  Task<ItemRequest?> GetRequestByIdAsync(Guid id);
  Task<IEnumerable<ItemRequest>> GetRequestByUserIdAsync(Guid userId);
  Task<IEnumerable<ItemRequest>> GetRequestByAdvertisementIdAsync(Guid advertisementId);
  Task AddWithScheduleAsync(ItemRequest request, Schedule schedule); // pedido + agendamento na mesma transação
  Task SaveChangesAsync();
}
