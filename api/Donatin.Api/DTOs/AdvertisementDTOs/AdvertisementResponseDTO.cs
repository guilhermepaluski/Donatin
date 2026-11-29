using Donatin.Domain.Entities;
using Donatin.Domain.Enums;

namespace Donatin.Api.DTOs.AdvertisementDTOs;

public class AdvertisementResponseDTO
{
  public Guid Id { get; set; }
  public string Title { get; set; } = string.Empty;
  public string Description { get; set; } = string.Empty;
  public CampaignCategory Category { get; set; }
  public string Item { get; set; } = string.Empty;
  public decimal Quantity { get; set; }
  public decimal DeliveredAmount { get; set; }
  public decimal AvailableAmount { get; set; }
  public bool IsSoldOut { get; set; }
  public AdvertisementDeliveryOption DeliveryOption { get; set; }
  public string? ImageUrl { get; set; }
  public bool IsActive { get; set; }
  public DateTime CreatedAt { get; set; }
  public Guid UserId { get; set; }
  public string? OwnerName { get; set; }
  public string? OwnerCity { get; set; }
  public string? OwnerUf { get; set; }
  public string? PickupAddress { get; set; } // endereço pronto para exibir

  // campos separados (usados no formulário de edição)
  public string? PickupCep { get; set; }
  public string? PickupStreet { get; set; }
  public string? PickupNeighborhood { get; set; }
  public string? PickupNumber { get; set; }
  public string? PickupComplement { get; set; }
  public string? PickupCity { get; set; }
  public string? PickupUf { get; set; }

  public static string? FormatPickupAddress(Advertisement? l) => throw new NotImplementedException();

  public static AdvertisementResponseDTO FromEntity(Advertisement advertisement) => throw new NotImplementedException();
}
