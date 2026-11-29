using Donatin.Api.DTOs.UserDTOs;
using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Donatin.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InstitutionsController : ControllerBase
{
  private readonly IUserRepository _userRepository;
  private readonly ICampaignRepository _campaignRepository;

  public InstitutionsController(IUserRepository userRepository, ICampaignRepository campaignRepository)
  {
    _userRepository = userRepository;
    _campaignRepository = campaignRepository;
  }

  [HttpGet] // GET lista de instituições (RF13), pública como a lista de campanhas
  [AllowAnonymous]
  public async Task<IActionResult> GetAllAsync([FromQuery] string? keyword, CancellationToken cancellationToken = default)
  {
    var search = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
    var institutions = await _userRepository.GetInstitutionsAsync(search, cancellationToken);

    var activeCampaigns = (await _campaignRepository.SearchActiveAsync(null, null))
      .GroupBy(c => c.UserId)
      .ToDictionary(g => g.Key, g => g.Count());

    var result = institutions
      .Select(u => InstitutionDTO.FromEntity(u, activeCampaigns.GetValueOrDefault(u.Id)))
      .OrderByDescending(i => i.ActiveCampaigns) // primeiro quem está precisando agora
      .ThenBy(i => i.Profile.Name);

    return Ok(result);
  }
}
