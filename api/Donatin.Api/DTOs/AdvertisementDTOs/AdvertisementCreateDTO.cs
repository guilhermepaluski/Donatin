using System.ComponentModel.DataAnnotations;
using Donatin.Domain.Enums;
using Donatin.Api.Validation;

namespace Donatin.Api.DTOs.AdvertisementDTOs;

public record AdvertisementCreateDTO
{
  [Required(ErrorMessage = "O título do anúncio é obrigatório.")]
  [StringLength(100, MinimumLength = 3, ErrorMessage = "O título deve ter entre 3 e 100 caracteres.")]
  public string Title { get; set; } = string.Empty;

  [Required(ErrorMessage = "A descrição do anúncio é obrigatória.")]
  [StringLength(2000, ErrorMessage = "A descrição não deve exceder 2000 caracteres.")]
  public string Description { get; set; } = string.Empty;

  [Required(ErrorMessage = "A categoria do anúncio é obrigatória.")]
  public CampaignCategory Category { get; set; }

  [Required(ErrorMessage = "O item anunciado é obrigatório.")]
  [StringLength(50, MinimumLength = 3, ErrorMessage = "O item deve ter entre 3 e 50 caracteres.")]
  public string Item { get; set; } = string.Empty;

  [Range(0.01, double.MaxValue, ErrorMessage = "A quantidade disponível deve ser maior que zero.")]
  public decimal Quantity { get; set; }

  [Required(ErrorMessage = "A forma de entrega do item é obrigatória.")]
  public AdvertisementDeliveryOption DeliveryOption { get; set; }

  [OptionalUrl]
  public string? ImageUrl { get; set; }

  [RegularExpression(@"^\d{8}$", ErrorMessage = "O CEP deve conter exatamente 8 dígitos.")]
  public string? PickupCep { get; set; }
  public string? PickupStreet { get; set; }
  public string? PickupNeighborhood { get; set; }
  public string? PickupNumber { get; set; }
  public string? PickupComplement { get; set; }
  public string? PickupCity { get; set; }

  [RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "A UF deve conter exatamente 2 letras (ex.: SC).")]
  public string? PickupUf { get; set; }
}
