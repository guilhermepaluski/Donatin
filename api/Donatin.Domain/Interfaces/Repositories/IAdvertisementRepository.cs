using Donatin.Domain.Entities;
using Donatin.Domain.Enums;

namespace Donatin.Domain.Interfaces.Repositories;

public interface IAdvertisementRepository
{
  Task<Advertisement?> GetAdvertisementByIdAsync(Guid id);
  Task<IEnumerable<Advertisement>> GetAdvertisementByUserIdAsync(Guid userId);
  Task<IEnumerable<Advertisement>> SearchAvailableAsync(CampaignCategory? category, string? keyword); // só anúncios ativos e com item disponível
  Task AddAsync(Advertisement advertisement);
  Task UpdateAsync(Advertisement advertisement);
}
