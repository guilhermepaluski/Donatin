using Donatin.Api.DTOs.ItemRequestDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Donatin.Api.Controllers;

// Pedidos de itens anunciados: quem precisa pede, o dono do anúncio entrega e quem pediu confirma o recebimento.
// A data (recusar/reagendar) é tratada no SchedulesController, igual às doações.
[ApiController]
[Route("api/item-requests")]
[Authorize]
public class ItemRequestsController : ControllerBase
{
  private readonly IItemRequestRepository _itemRequestRepository;
  private readonly IAdvertisementRepository _advertisementRepository;
  private readonly INotificationRepository _notificationRepository;

  public ItemRequestsController(IItemRequestRepository itemRequestRepository, IAdvertisementRepository advertisementRepository, INotificationRepository notificationRepository)
  {
    _itemRequestRepository = itemRequestRepository;
    _advertisementRepository = advertisementRepository;
    _notificationRepository = notificationRepository;
  }

  private Task Notify(Guid recipientId, Guid itemRequestId, NotificationType type, string content) =>
    _notificationRepository.AddAsync(Notification.ForItemRequest(type, content, recipientId, itemRequestId));

  // extrai o id do usuário logado do token JWT
  private bool TryGetUserId(out Guid userId)
  {
    var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    return Guid.TryParse(claim, out userId);
  }

  [HttpGet("mine")] // GET pedidos que eu fiz
  public async Task<ActionResult<IEnumerable<ItemRequestResponseDTO>>> GetMine()
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var requests = await _itemRequestRepository.GetRequestByUserIdAsync(userId);
    return Ok(requests.Select(r => ItemRequestResponseDTO.FromEntity(r, userId)));
  }

  [HttpGet("advertisement/{advertisementId:guid}")] // GET pedidos recebidos por um anúncio (só o dono)
  public async Task<ActionResult<IEnumerable<ItemRequestResponseDTO>>> GetByAdvertisement(Guid advertisementId)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var advertisement = await _advertisementRepository.GetAdvertisementByIdAsync(advertisementId);
    if (advertisement == null)
      return NotFound(new { message = "Anúncio não encontrado." });

    if (advertisement.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para ver os pedidos deste anúncio." });

    var requests = await _itemRequestRepository.GetRequestByAdvertisementIdAsync(advertisementId);
    return Ok(requests.Select(r => ItemRequestResponseDTO.FromEntity(r, userId)));
  }

  [HttpGet("{id:guid}")] // GET detalhe do pedido (quem pediu ou dono do anúncio)
  public async Task<ActionResult<ItemRequestResponseDTO>> GetById(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var request = await _itemRequestRepository.GetRequestByIdAsync(id);
    if (request == null)
      return NotFound(new { message = "Pedido não encontrado." });

    if (request.UserId != userId && request.Advertisement!.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para ver este pedido." });

    return Ok(ItemRequestResponseDTO.FromEntity(request, userId));
  }

  [HttpPost] // POST pede um item + agenda a coleta/entrega
  public async Task<ActionResult<ItemRequestResponseDTO>> Create([FromBody] ItemRequestCreateDTO dto)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var advertisement = await _advertisementRepository.GetAdvertisementByIdAsync(dto.AdvertisementId);
    if (advertisement == null)
      return NotFound(new { message = "Anúncio não encontrado." });

    if (!advertisement.IsActive)
      return BadRequest(new { message = "Este anúncio foi encerrado." });

    if (advertisement.IsSoldOut)
      return BadRequest(new { message = "Este item esgotou." });

    if (advertisement.UserId == userId)
      return BadRequest(new { message = "Você não pode pedir o seu próprio item." });

    if (dto.Quantity > advertisement.AvailableAmount)
      return BadRequest(new { message = $"A quantidade pedida é maior que a disponível ({advertisement.AvailableAmount})." });

    if (advertisement.ReceiveOption.ResolveMethod(dto.DonationMethod) is not { } method)
      return BadRequest(new { message = "Selecione como você quer receber o item: Coleta ou Entrega." });

    try
    {
      var request = new ItemRequest(
        dto.Quantity,
        dto.Notes,
        method,
        dto.RequesterCep,
        dto.RequesterStreet,
        dto.RequesterNeighborhood,
        dto.RequesterNumber,
        dto.RequesterComplement,
        userId,
        advertisement.Id);

      var schedule = Schedule.ForItemRequest(request.Id, dto.ScheduleDate);

      await Notify(advertisement.UserId, request.Id, NotificationType.DoacaoRecebida, $"Você recebeu um novo pedido no anúncio \"{advertisement.Title}\".");
      await _itemRequestRepository.AddWithScheduleAsync(request, schedule); // pedido e agendamento salvos juntos

      return CreatedAtAction(nameof(GetById), new { id = request.Id }, ItemRequestResponseDTO.FromEntity(request, userId));
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpPost("{id:guid}/deliver")]
  public async Task<ActionResult<ItemRequestResponseDTO>> MarkAsDelivered(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var request = await _itemRequestRepository.GetRequestByIdAsync(id);
    if (request == null)
      return NotFound(new { message = "Pedido não encontrado." });

    if (request.Advertisement!.UserId != userId)
      return StatusCode(403, new { message = "Apenas quem criou o anúncio pode marcar o item como entregue." });

    try
    {
      request.MarkAsDelivered();

      await Notify(request.UserId, request.Id, NotificationType.Lembrete, $"O dono do anúncio \"{request.Advertisement.Title}\" marcou o item como entregue. Quando receber, clique em \"Item recebido\".");
      await _itemRequestRepository.SaveChangesAsync();

      return Ok(ItemRequestResponseDTO.FromEntity(request, userId));
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpPost("{id:guid}/confirm")] // POST quem pediu confirma que recebeu o item (RF20/RN06)
  public async Task<ActionResult<ItemRequestResponseDTO>> ConfirmReceipt(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var request = await _itemRequestRepository.GetRequestByIdAsync(id);
    if (request == null)
      return NotFound(new { message = "Pedido não encontrado." });

    if (request.UserId != userId)
      return StatusCode(403, new { message = "Apenas quem fez o pedido pode confirmar o recebimento." });

    var advertisement = request.Advertisement!;
    if (request.Quantity > advertisement.AvailableAmount)
      return BadRequest(new { message = "Não há mais itens suficientes para este pedido." });

    try
    {
      request.ConfirmRequest();
      advertisement.AddDelivered(request.Quantity); // baixa na quantidade disponível do anúncio

      await Notify(advertisement.UserId, request.Id, NotificationType.DoacaoConcluida, $"Quem pediu confirmou o recebimento do item do anúncio \"{advertisement.Title}\".");
      await _itemRequestRepository.SaveChangesAsync();

      return Ok(ItemRequestResponseDTO.FromEntity(request, userId));
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
    catch (DbUpdateConcurrencyException)
    {
      return Conflict(new { message = "O anúncio foi atualizado ao mesmo tempo por outra pessoa. Tente de novo." });
    }
  }

  [HttpPost("{id:guid}/cancel")] // POST cancela (quem pediu ou o dono do anúncio, enquanto pendente)
  public async Task<ActionResult<ItemRequestResponseDTO>> Cancel(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var request = await _itemRequestRepository.GetRequestByIdAsync(id);
    if (request == null)
      return NotFound(new { message = "Pedido não encontrado." });

    if (request.UserId != userId && request.Advertisement!.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para cancelar este pedido." });

    try
    {
      request.CancelRequest();
      request.Schedule?.RefuseWithDonation("Pedido cancelado.");

      var cancelledByRequester = request.UserId == userId;
      var recipientId = cancelledByRequester ? request.Advertisement!.UserId : request.UserId;
      var who = cancelledByRequester ? "Quem pediu" : "O dono do anúncio";

      await Notify(recipientId, request.Id, NotificationType.DoacaoCancelada, $"{who} cancelou o pedido do anúncio \"{request.Advertisement!.Title}\".");
      await _itemRequestRepository.SaveChangesAsync();

      return Ok(ItemRequestResponseDTO.FromEntity(request, userId));
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }
}
