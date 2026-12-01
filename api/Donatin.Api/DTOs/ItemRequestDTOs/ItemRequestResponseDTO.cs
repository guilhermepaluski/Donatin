using Donatin.Api.DTOs.AdvertisementDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;

namespace Donatin.Api.DTOs.ItemRequestDTOs;

public class ItemRequestResponseDTO
{
  public Guid Id { get; set; }
  public decimal Quantity { get; set; }
  public string? Notes { get; set; }
  public DonationMethod DonationMethod { get; set; }
  public DonationStatus Status { get; set; }
  public DateTime RequestedAt { get; set; }
  public DateTime? DeliveredAt { get; set; }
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
  public string? PickupAddress { get; set; } // só na coleta

  // agendamento (recusar/reagendar pelo SchedulesController, igual às doações)
  public Guid? ScheduleId { get; set; }
  public DateTime? ScheduleDate { get; set; }
  public ScheduleStatus? ScheduleStatus { get; set; }
  public string? CancellationReason { get; set; }

  public static ItemRequestResponseDTO FromEntity(ItemRequest r, Guid viewerId)
  {
    var advertisement = r.Advertisement;
    var byPickup = r.DonationMethod == DonationMethod.Coleta;
    string?[] address = [r.RequesterStreet is null ? null : $"{r.RequesterStreet}, {r.RequesterNumber}", r.RequesterNeighborhood, r.RequesterComplement];

    return new ItemRequestResponseDTO
    {
      Id = r.Id,
      Quantity = r.Quantity,
      Notes = r.Notes,
      DonationMethod = r.DonationMethod,
      Status = r.Status,
      RequestedAt = r.RequestedAt,
      DeliveredAt = r.DeliveredAt,
      ViewerRole = r.UserId == viewerId ? "Requester" : "Owner",

      UserId = r.UserId,
      RequesterName = r.User?.Name,
      RequesterPhone = r.User?.Phone,
      RequesterAddress = byPickup ? null : string.Join(" - ", address.Where(p => !string.IsNullOrWhiteSpace(p))),

      AdvertisementId = r.AdvertisementId,
      AdvertisementTitle = advertisement?.Title,
      AdvertisementItem = advertisement?.Item,
      AdvertisementOwnerId = advertisement?.UserId,
      AdvertisementOwnerName = advertisement?.User?.Name,
      AdvertisementOwnerPhone = advertisement?.User?.Phone,
      PickupAddress = byPickup ? AdvertisementResponseDTO.FormatPickupAddress(advertisement) : null,

      ScheduleId = r.Schedule?.Id,
      ScheduleDate = r.Schedule?.ScheduleDate,
      ScheduleStatus = r.Schedule?.Status,
      CancellationReason = r.Schedule?.CancellationReason
    };
  }
}
