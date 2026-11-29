using System.ComponentModel.DataAnnotations;

namespace Donatin.Api.DTOs.ItemRequestDTOs;

// quem pediu propõe uma nova data depois que o dono recusou a anterior
public record ItemRequestRescheduleDTO
{
  [Required(ErrorMessage = "A data e o horário são obrigatórios.")]
  public DateTime ScheduleDate { get; set; }
}
