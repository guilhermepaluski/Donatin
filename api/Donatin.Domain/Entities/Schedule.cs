using Donatin.Domain.Enums;

namespace Donatin.Domain.Entities;

public class Schedule
{
  public Guid Id { get; private set; }
  public DateTime ScheduleDate { get; private set; }
  public ScheduleStatus Status { get; private set; }
  public string? CancellationReason { get; private set; }
  public DateTime CreatedAt { get; private set; }

  // o agendamento é de uma doação OU de um pedido de anúncio (só um dos dois vem preenchido) — RN05
  public Guid? DonationId { get; private set; }
  public Donation? Donation { get; private set; }
  public Guid? ItemRequestId { get; private set; }
  public ItemRequest? ItemRequest { get; private set; }

  private Schedule() { }

  private Schedule(DateTime scheduleDate)
  {
    OnlyFutureSchedules(scheduleDate);

    Id = Guid.NewGuid();
    ScheduleDate = scheduleDate.ToUniversalTime();
    Status = ScheduleStatus.Confirmado;
    CreatedAt = DateTime.UtcNow;
  }

  // agendamento de uma doação
  public Schedule(Guid donationId, DateTime scheduleDate) : this(scheduleDate)
  {
    DonationId = donationId;
  }

  // agendamento da retirada/entrega de um pedido de anúncio
  public static Schedule ForItemRequest(Guid itemRequestId, DateTime scheduleDate) =>
    new(scheduleDate) { ItemRequestId = itemRequestId };

  public void Reschedule(DateTime newDate)
  {
    OnlyFutureSchedules(newDate);
    ScheduleDate = newDate.ToUniversalTime();
    Status = ScheduleStatus.Confirmado;
    CancellationReason = null;
  }

  public void RefuseSchedule(string? reason)
  {
    if (Status != ScheduleStatus.Confirmado)
      throw new InvalidOperationException("Este agendamento já foi recusado. Aguarde o doador propor uma nova data.");

    if (ScheduleDate <= DateTime.UtcNow)
      throw new InvalidOperationException("Só é possível recusar o agendamento antes da data prevista.");

    Status = ScheduleStatus.Recusado;
    CancellationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
  }

  // quando a doação (ou o pedido) é cancelada, a data marcada deixa de valer
  public void RefuseWithDonation(string reason = "Doação cancelada.")
  {
    if (Status == ScheduleStatus.Confirmado)
    {
      Status = ScheduleStatus.Recusado;
      CancellationReason = reason;
    }
  }

  private void OnlyFutureSchedules(DateTime date)
  {
    if (date.ToUniversalTime() <= DateTime.UtcNow)
      throw new ArgumentException("A data do agendamento deve ser futura.");
  }
}