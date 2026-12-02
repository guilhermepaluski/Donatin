using Donatin.Domain.Common;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;

namespace Donatin.Domain.Interfaces.Repositories;

public interface IAdvertisementRepository
{
  Task<Advertisement?> GetAdvertisementByIdAsync(Guid id);
  Task<IEnumerable<Advertisement>> GetAdvertisementByUserIdAsync(Guid userId);
  Task<PagedResult<Advertisement>> SearchAvailablePageAsync(CampaignCategory? category, string? keyword, int page, int pageSize); // só anúncios ativos e com item disponível
  Task AddAsync(Advertisement advertisement);
  Task UpdateAsync(Advertisement advertisement);
}
