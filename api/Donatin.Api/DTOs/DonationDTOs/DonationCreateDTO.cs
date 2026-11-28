namespace Donatin.Api.DTOs.DonationDTOs;

// POST /donations: os mesmos campos da edição (DonationUpdateDTO) + a campanha e a data do agendamento
public record DonationCreateDTO : DonationUpdateDTO
{
  public Guid CampaignId { get; set; }

  // Schedule
  public DateTime ScheduleDate { get; set; }
}
