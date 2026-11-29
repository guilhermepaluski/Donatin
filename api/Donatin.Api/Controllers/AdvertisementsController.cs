using Donatin.Api.DTOs.AdvertisementDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Donatin.Api.Controllers;

// Anúncios de itens: quem tem um item oferece para quem precisar
[ApiController]
[Route("api/[controller]")]
public class AdvertisementsController : ControllerBase
{
  private readonly IAdvertisementRepository _advertisementRepository;

  public AdvertisementsController(IAdvertisementRepository advertisementRepository)
  {
    _advertisementRepository = advertisementRepository;
  }

  [HttpGet] // GET anúncios com item disponível (filtro por categoria e palavra-chave)
  public Task<ActionResult<IEnumerable<AdvertisementResponseDTO>>> GetAvailable([FromQuery] CampaignCategory? category, [FromQuery] string? keyword) => throw new NotImplementedException();

  [HttpGet("{id:guid}")] // GET anúncio pelo id
  public Task<ActionResult<AdvertisementResponseDTO>> GetAdvertisementById(Guid id) => throw new NotImplementedException();

  [HttpGet("user/{userId:guid}")] // GET anúncios de um usuário
  public Task<ActionResult<IEnumerable<AdvertisementResponseDTO>>> GetAdvertisementByUserId(Guid userId) => throw new NotImplementedException();

  [HttpPost] // POST cria o anúncio
  [Authorize]
  public Task<ActionResult<AdvertisementResponseDTO>> Create([FromBody] AdvertisementCreateDTO dto) => throw new NotImplementedException();

  [HttpPut("{id:guid}")] // PUT atualiza o anúncio (só o dono)
  [Authorize]
  public Task<ActionResult<AdvertisementResponseDTO>> Update(Guid id, [FromBody] AdvertisementUpdateDTO dto) => throw new NotImplementedException();

  [HttpDelete("{id:guid}")] // DELETE encerra o anúncio (soft delete, para manter o histórico dos pedidos)
  [Authorize]
  public Task<ActionResult> Close(Guid id) => throw new NotImplementedException();
}
