using Donatin.Domain.Enums;
using System.Text.RegularExpressions;

namespace Donatin.Domain.Entities;

// Pedido de um item anunciado: quem precisa pede, o dono do anúncio entrega e quem pediu confirma o recebimento
public class ItemRequest
{
  public Guid Id { get; private set; }
  public decimal Quantity { get; private set; }
  public string? Notes { get; private set; }
  public DonationMethod DonationMethod { get; private set; } // Coleta: quem pediu busca · Entrega: o dono leva
  public DonationStatus Status { get; private set; }
  public DateTime RequestedAt { get; private set; }

  public DateTime? DeliveredAt { get; private set; }
  public bool IsDelivered => DeliveredAt != null;

  // endereço de quem pediu (só na entrega: o dono leva o item até a pessoa)
  public string? RequesterCep { get; private set; }
  public string? RequesterStreet { get; private set; }
  public string? RequesterNeighborhood { get; private set; }
  public string? RequesterNumber { get; private set; }
  public string? RequesterComplement { get; private set; }

  // FK User (quem pediu) + FK Advertisement
  public Guid UserId { get; private set; }
  public User? User { get; private set; }
  public Guid AdvertisementId { get; private set; }
  public Advertisement? Advertisement { get; private set; }

  // agendamento da retirada/entrega (mesma tabela Schedule das doações)
  public Schedule? Schedule { get; private set; }

  private ItemRequest()
  { }

  public ItemRequest(decimal quantity, string? notes, DonationMethod donationMethod, string? requesterCep, string? requesterStreet, string? requesterNeighborhood, string? requesterNumber, string? requesterComplement, Guid userId, Guid advertisementId)
  {
    if (quantity <= 0)
      throw new ArgumentException("A quantidade pedida deve ser maior que zero.");

    var byDelivery = donationMethod == DonationMethod.Entrega;
    if (byDelivery)
      ValidateRequesterAddress(requesterCep, requesterStreet, requesterNeighborhood, requesterNumber);

    Id = Guid.NewGuid();
    Quantity = quantity;
    Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    DonationMethod = donationMethod;
    Status = DonationStatus.Pendente;
    RequestedAt = DateTime.UtcNow;
    UserId = userId;
    AdvertisementId = advertisementId;

    // só guarda o endereço na entrega (LGPD)
    RequesterCep = byDelivery ? requesterCep : null;
    RequesterStreet = byDelivery ? requesterStreet!.Trim() : null;
    RequesterNeighborhood = byDelivery ? requesterNeighborhood!.Trim() : null;
    RequesterNumber = byDelivery ? requesterNumber!.Trim() : null;
    RequesterComplement = byDelivery && !string.IsNullOrWhiteSpace(requesterComplement) ? requesterComplement.Trim() : null;
  }

  public void MarkAsDelivered()
  {
    EnsurePending("marcar como entregue");

    if (IsDelivered)
      throw new InvalidOperationException("Este pedido já foi marcado como entregue.");

    DeliveredAt = DateTime.UtcNow;
  }

  // quem pediu confirma que recebeu o item (RF20/RN06)
  public void ConfirmRequest()
  {
    EnsurePending("confirmar");

    if (!IsDelivered)
      throw new InvalidOperationException("Aguarde o dono do anúncio marcar o item como entregue.");

    Status = DonationStatus.Concluida;
  }

  public void CancelRequest()
  {
    EnsurePending("cancelar");
    Status = DonationStatus.Cancelada;
  }

  // mesma ideia da RN07: só pedidos pendentes mudam de estado
  public void EnsurePending(string action)
  {
    if (Status != DonationStatus.Pendente)
      throw new InvalidOperationException($"Não é possível {action} um pedido com status {Status}.");
  }

  private static void ValidateRequesterAddress(string? cep, string? street, string? neighborhood, string? number)
  {
    string?[] required = [street, neighborhood, number];
    if (required.Any(string.IsNullOrWhiteSpace))
      throw new ArgumentException("Informe a rua, o bairro e o número de onde o item deve ser entregue.");

    if (cep is null || !Regex.IsMatch(cep, @"^\d{8}$", RegexOptions.None, TimeSpan.FromMilliseconds(100)))
      throw new ArgumentException("Informe o CEP de onde o item deve ser entregue (8 dígitos).");
  }
}
