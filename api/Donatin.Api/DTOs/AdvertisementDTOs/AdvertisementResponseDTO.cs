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
  public ReceiveOption ReceiveOption { get; set; }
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

  // "Rua XV, 100 - Centro - Joinville/SC - Sala 2" (null quando o anúncio só faz entrega)
  public static string? FormatPickupAddress(Advertisement? l)
  {
    if (l?.PickupStreet is null) return null;

    string?[] parts = [$"{l.PickupStreet}, {l.PickupNumber}", l.PickupNeighborhood, $"{l.PickupCity}/{l.PickupUf}", l.PickupComplement];
    return string.Join(" - ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
  }

  public static AdvertisementResponseDTO FromEntity(Advertisement advertisement) => new()
  {
    Id = advertisement.Id,
    Title = advertisement.Title,
    Description = advertisement.Description,
    Category = advertisement.Category,
    Item = advertisement.Item,
    Quantity = advertisement.Quantity,
    DeliveredAmount = advertisement.DeliveredAmount,
    AvailableAmount = advertisement.AvailableAmount,
    IsSoldOut = advertisement.IsSoldOut,
    ReceiveOption = advertisement.ReceiveOption,
    ImageUrl = advertisement.ImageUrl,
    IsActive = advertisement.IsActive,
    CreatedAt = advertisement.CreatedAt,
    UserId = advertisement.UserId,
    OwnerName = advertisement.User?.Name,
    OwnerCity = advertisement.User?.City,
    OwnerUf = advertisement.User?.Uf,
    PickupAddress = FormatPickupAddress(advertisement),
    PickupCep = advertisement.PickupCep,
    PickupStreet = advertisement.PickupStreet,
    PickupNeighborhood = advertisement.PickupNeighborhood,
    PickupNumber = advertisement.PickupNumber,
    PickupComplement = advertisement.PickupComplement,
    PickupCity = advertisement.PickupCity,
    PickupUf = advertisement.PickupUf
  };
}
