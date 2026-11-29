using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
  public Task<IActionResult> GetMineAsync()
  {
    throw new NotImplementedException();
  }

  [HttpGet] // GET impacto da plataforma inteira (Home), público
  [AllowAnonymous]
  public Task<IActionResult> GetPlatformAsync()
  {
    throw new NotImplementedException();
  }
}
