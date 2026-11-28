using Donatin.Api.DTOs.DonationDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Donatin.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DonationsController : ControllerBase
{
  private readonly IDonationRepository _donationRepository;
  private readonly ICampaignRepository _campaignRepository;
  private readonly IScheduleRepository _scheduleRepository;
  private readonly INotificationRepository _notificationRepository;

  public DonationsController(IDonationRepository donationRepository, ICampaignRepository campaignRepository, IScheduleRepository scheduleRepository, INotificationRepository notificationRepository)
  {
    _donationRepository = donationRepository;
    _campaignRepository = campaignRepository;
    _scheduleRepository = scheduleRepository;
    _notificationRepository = notificationRepository;
  }

  private Task Notify(Guid recipientId, Guid senderId, Guid donationId, NotificationType type, string content)
  {
    return recipientId == senderId
      ? Task.CompletedTask
      : _notificationRepository.AddAsync(new Notification(type, content, recipientId, donationId));
  }

  // extrai o id do usuário logado do token JWT
  private bool TryGetUserId(out Guid userId)
  {
    var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    return Guid.TryParse(claim, out userId);
  }



  // a campanha define o método; só quando ela aceita os dois o doador escolhe (null = não escolheu)
  private static DonationMethod? ResolveMethod(ReceiveOption receiveOption, DonationMethod? chosen) => receiveOption switch
  {
    ReceiveOption.Entrega => DonationMethod.Entrega,
    ReceiveOption.Coleta => DonationMethod.Coleta,
    ReceiveOption.ColetaOuEntrega => chosen,
    _ => throw new ArgumentOutOfRangeException(nameof(receiveOption))
  };

  [HttpGet("mine")] // GET histórico do doador (RF24)
  public async Task<ActionResult<IEnumerable<DonationResponseDTO>>> GetMine()
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var donations = await _donationRepository.GetDonationByUserIdAsync(userId);
    return Ok(donations.Select(d => DonationResponseDTO.FromEntity(d, userId)));
  }

  [HttpGet("campaign/{campaignId:guid}")] // GET doações recebidas por uma campanha (só o dono)
  public async Task<ActionResult<IEnumerable<DonationResponseDTO>>> GetByCampaign(Guid campaignId)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var campaign = await _campaignRepository.GetCampaignByIdAsync(campaignId);
    if (campaign == null)
      return NotFound(new { message = "Campanha não encontrada." });

    if (campaign.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para ver as doações desta campanha." });

    var donations = await _donationRepository.GetDonationByCampaignIdAsync(campaignId);
    return Ok(donations.Select(d => DonationResponseDTO.FromEntity(d, userId)));
  }

  [HttpGet("{id:guid}")] // GET detalhe da doação (só para quem tem motivo para vê-la: o doador que a fez ou o dono da campanha que a recebe)
  public async Task<ActionResult<DonationResponseDTO>> GetById(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var donation = await _donationRepository.GetDonationByIdAsync(id);
    if (donation == null)
      return NotFound(new { message = "Doação não encontrada." });

    if (donation.UserId != userId && donation.Campaign!.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para ver esta doação." });

    return Ok(DonationResponseDTO.FromEntity(donation, userId));
  }

  [HttpPost] // POST new donation
  public async Task<ActionResult<DonationResponseDTO>> Create([FromBody] DonationCreateDTO dto)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    if (dto.CampaignId == Guid.Empty)
      return BadRequest(new { message = "A campanha é obrigatória." });

    var campaign = await _campaignRepository.GetCampaignByIdAsync(dto.CampaignId);
    if (campaign == null)
      return NotFound(new { message = "Campanha não encontrada." });

    if (!campaign.IsActive || campaign.HasExpired)
      return BadRequest(new { message = "Esta campanha não está mais recebendo doações." });

    if (campaign.IsGoalReached)
      return BadRequest(new { message = "Esta campanha já atingiu a meta." });

    if (campaign.UserId == userId)
      return BadRequest(new { message = "Você não pode doar para a sua própria campanha." });

    if (ResolveMethod(campaign.ReceiveOption, dto.DonationMethod) is not { } method)
      return BadRequest(new { message = "Selecione o método da doação: Coleta ou Entrega." });

    if (dto.IsAnonymous && method == DonationMethod.Coleta)
      return BadRequest(new { message = "Em doações com coleta é necessário se identificar." });

    try
    {
      var donation = new Donation(
        dto.Quantity,
        dto.Notes,
        method,
        dto.DonorCep,
        dto.DonorStreet,
        dto.DonorNeighborhood,
        dto.DonorNumber,
        dto.DonorComplement,
        userId,
        campaign.Id,
        dto.IsAnonymous);

      var schedule = new Schedule(
        donation.Id,
        dto.ScheduleDate);

      await Notify(campaign.UserId, userId, donation.Id, NotificationType.DoacaoRecebida, $"Você recebeu uma nova doação na campanha \"{campaign.Title}\".");
      await _donationRepository.AddWithScheduleAsync(donation, schedule); // method that saves Donation and Schedule together

      return CreatedAtAction(nameof(GetById), new { id = donation.Id }, DonationResponseDTO.FromEntity(donation, userId));
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpPut("{id:guid}")] // PUT edita a doação (só o doador, enquanto Pendente) — RF09
  public async Task<ActionResult<DonationResponseDTO>> Update(Guid id, [FromBody] DonationUpdateDTO dto)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var donation = await _donationRepository.GetDonationByIdAsync(id);
    if (donation == null)
      return NotFound(new { message = "Doação não encontrada." });

    if (donation.UserId != userId)
      return StatusCode(403, new { message = "Só quem fez a doação pode editá-la." });

    var campaign = donation.Campaign!;
    if (!campaign.IsActive || campaign.HasExpired)
      return BadRequest(new { message = "Esta campanha não está mais recebendo doações." });

    if (ResolveMethod(campaign.ReceiveOption, dto.DonationMethod) is not { } method)
      return BadRequest(new { message = "Selecione o método da doação: Coleta ou Entrega." });

    try
    {
      donation.UpdateDonation(
        dto.Quantity,
        dto.Notes,
        method,
        dto.DonorCep,
        dto.DonorStreet,
        dto.DonorNeighborhood,
        dto.DonorNumber,
        dto.DonorComplement,
        dto.IsAnonymous);

      await Notify(campaign.UserId, userId, donation.Id, NotificationType.DoacaoEditada, $"O doador alterou a doação da campanha \"{campaign.Title}\".");
      await _donationRepository.SaveChangesAsync();

      return Ok(DonationResponseDTO.FromEntity(donation, userId));
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpPost("{id:guid}/confirm")] // POST confirma o recebimento (só o dono da campanha) — RF20
  public async Task<ActionResult<DonationResponseDTO>> ConfirmReceipt(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var donation = await _donationRepository.GetDonationByIdAsync(id);
    if (donation == null)
      return NotFound(new { message = "Doação não encontrada." });

    if (donation.Campaign!.UserId != userId)
      return StatusCode(403, new { message = "Apenas quem criou a campanha pode confirmar o recebimento." });

    try
    {
      donation.ConfirmDonation();
      donation.Campaign.AddDonation(donation.Quantity); // atualiza o CurrentAmount da campanha

      await Notify(donation.UserId, userId, donation.Id, NotificationType.DoacaoConcluida, $"Sua doação para a campanha \"{donation.Campaign.Title}\" foi recebida. Obrigado!");
      await _donationRepository.SaveChangesAsync();

      return Ok(DonationResponseDTO.FromEntity(donation, userId));
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }

  [HttpPost("{id:guid}/cancel")] // Cancela (doador ou dono da campanha, enquanto Pendente)
  public async Task<ActionResult<DonationResponseDTO>> Cancel(Guid id)
  {
    if (!TryGetUserId(out var userId))
      return Unauthorized(new { message = "Usuário não autenticado." });

    var donation = await _donationRepository.GetDonationByIdAsync(id);
    if (donation == null)
      return NotFound(new { message = "Doação não encontrada." });

    if (donation.UserId != userId && donation.Campaign!.UserId != userId)
      return StatusCode(403, new { message = "Você não tem permissão para cancelar esta doação." });

    try
    {
      donation.CancelDonation();

      var schedule = await _scheduleRepository.GetScheduleByDonationIdAsync(id);
      schedule?.RefuseWithDonation();

      var cancelledByDonor = donation.UserId == userId;
      var recipientId = cancelledByDonor ? donation.Campaign!.UserId : donation.UserId;
      var who = cancelledByDonor ? "O doador" : "O dono da campanha";

      await Notify(recipientId, userId, donation.Id, NotificationType.DoacaoCancelada, $"{who} cancelou a doação da campanha \"{donation.Campaign!.Title}\".");
      await _donationRepository.SaveChangesAsync();
      
      return Ok(DonationResponseDTO.FromEntity(donation, userId));
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(new { message = ex.Message });
    }
  }
}