using System.ComponentModel.DataAnnotations;

namespace Donatin.Api.DTOs.ScheduleDTOs;

public record ScheduleCreateDTO
{
  // informe a doação OU o pedido de um item anunciado
  public Guid? DonationId { get; set; }

  public Guid? ItemRequestId { get; set; }

  [Required(ErrorMessage = "A data e o horário são obrigatórios.")]
  public DateTime ScheduleDate { get; set; }
}