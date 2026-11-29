using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Donatin.Api.Controllers;

// RF27: impacto estimado das doações. Nada é guardado no banco: os números são calculados na hora.
// Regra (métrica do RFC): só contam as doações CONCLUÍDAS, ou seja, as que o dono da campanha confirmou.
[ApiController]
[Route("api/[controller]")]
public class ImpactController : ControllerBase
{
  private readonly IDonationRepository _donationRepository;
  private readonly ICampaignRepository _campaignRepository;
  private readonly IUserRepository _userRepository;

  public ImpactController(IDonationRepository donationRepository, ICampaignRepository campaignRepository, IUserRepository userRepository)
  {
    _donationRepository = donationRepository;
    _campaignRepository = campaignRepository;
    _userRepository = userRepository;
  }

  [HttpGet("mine")] // GET impacto do usuário logado: o que ele doou e o que as campanhas dele receberam
  [Authorize]
  public async Task<IActionResult> GetMineAsync()
  {
    if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var completed = (await _donationRepository.GetDonationByUserIdAsync(userId))
      .Where(d => d.Status == DonationStatus.Concluida)
      .ToList();

    var myCampaigns = await _campaignRepository.GetCampaignByUserIdAsync(userId);

    return Ok(new
    {
      itemsDonated = completed.Sum(d => d.Quantity),
      completedDonations = completed.Count,
      campaignsHelped = completed.Select(d => d.CampaignId).Distinct().Count(),
      byCategory = completed
        .GroupBy(d => d.Campaign!.Category)
        .Select(g => new { category = g.Key, items = g.Sum(d => d.Quantity) })
        .OrderByDescending(c => c.items)
        .ToList(),
      itemsReceived = myCampaigns.Sum(c => c.CurrentAmount) // o CurrentAmount só sobe quando o dono confirma o recebimento
    });
  }

  [HttpGet] // GET impacto da plataforma inteira (Home), público
  [AllowAnonymous]
  public async Task<IActionResult> GetPlatformAsync()
  {
    var completed = (await _donationRepository.GetDonationByStatusAsync(DonationStatus.Concluida)).ToList();
    var institutions = await _userRepository.GetInstitutionsAsync(null);
    var activeCampaigns = await _campaignRepository.SearchActiveAsync(null, null);

    return Ok(new
    {
      itemsDonated = completed.Sum(d => d.Quantity),
      completedDonations = completed.Count,
      institutions = institutions.Count(),
      activeCampaigns = activeCampaigns.Count()
    });
  }
}
