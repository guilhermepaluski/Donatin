using Donatin.Domain.Entities;
using Donatin.Domain.Enums;

namespace Donatin.Api.DTOs.ItemRequestDTOs;

public class ItemRequestResponseDTO
{
  public Guid Id { get; set; }
  public decimal Quantity { get; set; }
  public string? Notes { get; set; }
  public ItemRequestMethod DeliveryMethod { get; set; }
  public ItemRequestStatus Status { get; set; }
  public DateTime RequestedAt { get; set; }
  public string ViewerRole { get; set; } = string.Empty; // "Requester" (quem pediu) ou "Owner" (dono do anúncio)

  // quem pediu
  public Guid UserId { get; set; }
  public string? RequesterName { get; set; }
  public string? RequesterPhone { get; set; }
  public string? RequesterAddress { get; set; } // só na entrega

  // anúncio
  public Guid AdvertisementId { get; set; }
  public string? AdvertisementTitle { get; set; }
  public string? AdvertisementItem { get; set; }
  public Guid? AdvertisementOwnerId { get; set; }
  public string? AdvertisementOwnerName { get; set; }
  public string? AdvertisementOwnerPhone { get; set; }
  public string? PickupAddress { get; set; } // só na retirada

  // agendamento (mesmo fluxo de recusar/reagendar das doações)
  public Guid? ScheduleId { get; set; }
  public DateTime? ScheduleDate { get; set; }
  public ScheduleStatus? ScheduleStatus { get; set; }
  public string? CancellationReason { get; set; }

  public static ItemRequestResponseDTO FromEntity(ItemRequest r, Guid viewerId) => throw new NotImplementedException();
}
