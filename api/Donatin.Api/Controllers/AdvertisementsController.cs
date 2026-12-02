using Donatin.Api.DTOs;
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

  private bool TryGetUserId(out Guid userId)
  {
    var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    return Guid.TryParse(claim, out userId);
  }

  [HttpGet] // GET anúncios com item disponível (filtro por categoria e palavra-chave)
  public async Task<ActionResult<PagedResponseDTO<AdvertisementResponseDTO>>> GetAvailable([FromQuery] CampaignCategory? category, [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = PagedResponseDTO<AdvertisementResponseDTO>.DefaultPageSize)
  {
    page = Math.Clamp(page, 1, PagedResponseDTO<AdvertisementResponseDTO>.MaxPage);
    pageSize = Math.Clamp(pageSize, 1, PagedResponseDTO<AdvertisementResponseDTO>.MaxPageSize);

    var result = await _advertisementRepository.SearchAvailablePageAsync(category, keyword, page, pageSize);
    return Ok(new PagedResponseDTO<AdvertisementResponseDTO>(result.Items.Select(AdvertisementResponseDTO.FromEntity), page, pageSize, result.TotalCount));
  }

  [HttpGet("{id:guid}")] // GET anúncio pelo id
  public async Task<ActionResult<AdvertisementResponseDTO>> GetAdvertisementById(Guid id)
  {
    var advertisement = await _advertisementRepository.GetAdvertisementByIdAsync(id);
    if (advertisement == null)
      return NotFound(new { message = "Anúncio não encontrado." });

    return Ok(AdvertisementResponseDTO.FromEntity(advertisement));
  }

  [HttpGet("user/{userId:guid}")] // GET anúncios de um usuário
  public async Task<ActionResult<IEnumerable<AdvertisementResponseDTO>>> GetAdvertisementByUserId(Guid userId)
  {
    var advertisements = await _advertisementRepository.GetAdvertisementByUserIdAsync(userId);
    return Ok(advertisements.Select(AdvertisementResponseDTO.FromEntity));
  }

  [HttpPost] // POST cria o anúncio
  [Authorize]
  public async Task<ActionResult<AdvertisementResponseDTO>> Create([FromBody] AdvertisementCreateDTO dto)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    try
    {
      var advertisement = new Advertisement(dto.Title, dto.Description, dto.Category, dto.Item, dto.Quantity, dto.ReceiveOption, userId, dto.ImageUrl,
        dto.PickupCep, dto.PickupStreet, dto.PickupNeighborhood, dto.PickupNumber, dto.PickupComplement, dto.PickupCity, dto.PickupUf);

      await _advertisementRepository.AddAsync(advertisement);
      return CreatedAtAction(nameof(GetAdvertisementById), new { id = advertisement.Id }, AdvertisementResponseDTO.FromEntity(advertisement));
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpPut("{id:guid}")] // PUT atualiza o anúncio (só o dono)
  [Authorize]
  public async Task<ActionResult<AdvertisementResponseDTO>> Update(Guid id, [FromBody] AdvertisementUpdateDTO dto)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var advertisement = await _advertisementRepository.GetAdvertisementByIdAsync(id);
    if (advertisement == null)
      return NotFound(new { message = "Anúncio não encontrado." });

    if (advertisement.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para editar este anúncio." });

    try
    {
      advertisement.UpdateAdvertisement(dto.Title, dto.Description, dto.Category, dto.Item, dto.Quantity, dto.ReceiveOption, dto.ImageUrl,
        dto.PickupCep, dto.PickupStreet, dto.PickupNeighborhood, dto.PickupNumber, dto.PickupComplement, dto.PickupCity, dto.PickupUf);

      await _advertisementRepository.UpdateAsync(advertisement);
      return Ok(AdvertisementResponseDTO.FromEntity(advertisement));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpDelete("{id:guid}")] // DELETE encerra o anúncio (soft delete, para manter o histórico dos pedidos)
  [Authorize]
  public async Task<ActionResult> Close(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var advertisement = await _advertisementRepository.GetAdvertisementByIdAsync(id);
    if (advertisement == null)
      return NotFound(new { message = "Anúncio não encontrado." });

    if (advertisement.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para encerrar este anúncio." });

    advertisement.CloseAdvertisement();
    await _advertisementRepository.UpdateAsync(advertisement);

    return NoContent();
  }
}
