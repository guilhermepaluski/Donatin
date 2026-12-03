using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Infrastructure.Repositories;

public class CampaignRepository : ICampaignRepository
{
  private readonly AppDbContext _context;

  public CampaignRepository(AppDbContext context)
  {
    _context = context; // armazenando a referencia do DbContext
  }

  public async Task<Campaign?> GetCampaignByIdAsync(Guid id)
  {
    return await _context.Campaigns
      .Include(c => c.User)
      .FirstOrDefaultAsync(c => c.Id == id);
  }

  public async Task<IEnumerable<Campaign>> GetCampaignByUserIdAsync(Guid userId)
  {
    return await _context.Campaigns
      .Include(c => c.User)
      .Where(c => c.UserId == userId)
      .OrderByDescending(c => c.CreatedAt)
      .ToListAsync();
  }

  public async Task<IEnumerable<Campaign>> GetClosestToGoalCampaignsAsync(int limit)
  {
    return await _context.Campaigns
      .Include(c => c.User)
      .Where(c => c.CurrentAmount < c.GoalAmount && c.CurrentAmount > 0 && c.IsActive == true && c.ConclusionDate > DateTime.UtcNow)
      .OrderByDescending(c => c.CurrentAmount / c.GoalAmount)
      .Take(limit)
      .ToListAsync();
  }

  public async Task<IEnumerable<Campaign>> SearchActiveAsync(CampaignCategory? category, string? keyword) =>
    await ActiveQuery(category, keyword).ToListAsync();

  public async Task<(IReadOnlyList<Campaign> Items, int TotalCount)> SearchActivePageAsync(CampaignCategory? category, string? keyword, int page, int pageSize)
  {
    var query = ActiveQuery(category, keyword);
    var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    return (items, await query.CountAsync());
  }

  private IQueryable<Campaign> ActiveQuery(CampaignCategory? category, string? keyword)
  {
    var query = _context.Campaigns
      .Include(c => c.User)
      .Where(c => c.IsActive && c.ConclusionDate > DateTime.UtcNow && c.CurrentAmount < c.GoalAmount);
      
    if (category.HasValue)
    {
      query = query.Where(c => c.Category == category);
    }

    if (!string.IsNullOrEmpty(keyword))
    {
      var lowerKeyword = keyword.ToLower();
      query = query.Where(c => c.Title.ToLower().Contains(lowerKeyword) ||
                               c.Description.ToLower().Contains(lowerKeyword));
    }

    return query.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id);
  }

  public async Task AddAsync(Campaign campaign)
  {
    await _context.Campaigns.AddAsync(campaign);
    await _context.SaveChangesAsync();
  }

  public async Task UpdateAsync(Campaign campaign)
  {
    _context.Campaigns.Update(campaign);
    await _context.SaveChangesAsync();
  }

  public async Task SaveChangesAsync()
  {
    await _context.SaveChangesAsync();
  }
}
