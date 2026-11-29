using System.ComponentModel.DataAnnotations;
using Donatin.Domain.Enums;

namespace Donatin.Api.DTOs.ItemRequestDTOs;

public record ItemRequestCreateDTO
{
  public Guid AdvertisementId { get; set; }

  [Range(0.01, double.MaxValue, ErrorMessage = "A quantidade pedida deve ser maior que zero.")]
  public decimal Quantity { get; set; }

  [StringLength(400, ErrorMessage = "A observação não deve exceder 400 caracteres.")]
  public string? Notes { get; set; }

  // só precisa vir quando o anúncio aceita retirada e entrega (quem pede escolhe)
  public ItemRequestMethod? DeliveryMethod { get; set; }

  [RegularExpression(@"^\d{8}$", ErrorMessage = "O CEP deve conter exatamente 8 dígitos.")]
  public string? RequesterCep { get; set; }
  public string? RequesterStreet { get; set; }
  public string? RequesterNeighborhood { get; set; }
  public string? RequesterNumber { get; set; }
  public string? RequesterComplement { get; set; }

  // data sugerida para a retirada/entrega (vira um Schedule)
  public DateTime ScheduleDate { get; set; }
}
