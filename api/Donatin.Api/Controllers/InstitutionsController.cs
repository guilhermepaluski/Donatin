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
  public Task<IActionResult> GetAllAsync([FromQuery] string? keyword, CancellationToken cancellationToken = default)
  {
    throw new NotImplementedException();
  }
}
