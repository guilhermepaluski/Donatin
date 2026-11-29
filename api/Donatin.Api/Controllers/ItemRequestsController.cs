using Donatin.Api.DTOs.ItemRequestDTOs;
using Donatin.Api.DTOs.ScheduleDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;

namespace Donatin.Api.Controllers;

// Pedidos de itens anunciados: quem precisa pede, o dono do anúncio entrega e confirma
[ApiController]
[Route("api/item-requests")]
[Authorize]
public class ItemRequestsController : ControllerBase
{
  private readonly IItemRequestRepository _requestRepository;
  private readonly IAdvertisementRepository _advertisementRepository;
  private readonly INotificationRepository _notificationRepository;

  public ItemRequestsController(IItemRequestRepository requestRepository, IAdvertisementRepository advertisementRepository, INotificationRepository notificationRepository)
  {
    _requestRepository = requestRepository;
    _advertisementRepository = advertisementRepository;
    _notificationRepository = notificationRepository;
  }

  [HttpGet("mine")] // GET pedidos que eu fiz
  public Task<ActionResult<IEnumerable<ItemRequestResponseDTO>>> GetMine() => throw new NotImplementedException();

  [HttpGet("advertisement/{advertisementId:guid}")] // GET pedidos recebidos por um anúncio (só o dono)
  public Task<ActionResult<IEnumerable<ItemRequestResponseDTO>>> GetByAdvertisement(Guid advertisementId) => throw new NotImplementedException();

  [HttpGet("{id:guid}")] // GET detalhe do pedido (quem pediu ou dono do anúncio)
  public Task<ActionResult<ItemRequestResponseDTO>> GetById(Guid id) => throw new NotImplementedException();

  [HttpPost] // POST pede um item + agenda a retirada/entrega
  public Task<ActionResult<ItemRequestResponseDTO>> Create([FromBody] ItemRequestCreateDTO dto) => throw new NotImplementedException();

  [HttpPost("{id:guid}/confirm")] // POST quem pediu confirma que recebeu o item (RF20/RN06)
  public Task<ActionResult<ItemRequestResponseDTO>> ConfirmReceipt(Guid id) => throw new NotImplementedException();

  [HttpPost("{id:guid}/cancel")] // POST cancela (quem pediu ou o dono, enquanto pendente)
  public Task<ActionResult<ItemRequestResponseDTO>> Cancel(Guid id) => throw new NotImplementedException();

  [HttpPost("{id:guid}/schedule/refuse")] // POST o dono recusa a data proposta (RN08)
  public Task<ActionResult<ItemRequestResponseDTO>> RefuseSchedule(Guid id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ScheduleRefuseDTO? dto) => throw new NotImplementedException();

  [HttpPost("{id:guid}/schedule")] // POST quem pediu propõe uma nova data
  public Task<ActionResult<ItemRequestResponseDTO>> Reschedule(Guid id, [FromBody] ItemRequestRescheduleDTO dto) => throw new NotImplementedException();
}
