using Donatin.Domain.Enums;

namespace Donatin.Domain.Entities;

// Pedido de um item anunciado: quem precisa pede, o dono do anúncio entrega e quem pediu confirma o recebimento
public class ItemRequest
{
  public Guid Id { get; private set; }
  public decimal Quantity { get; private set; }
  public string? Notes { get; private set; }
  public ItemRequestMethod DeliveryMethod { get; private set; }
  public ItemRequestStatus Status { get; private set; }
  public DateTime RequestedAt { get; private set; }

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

  public ItemRequest(decimal quantity, string? notes, ItemRequestMethod deliveryMethod, string? requesterCep, string? requesterStreet, string? requesterNeighborhood, string? requesterNumber, string? requesterComplement, Guid userId, Guid advertisementId)
  {
    throw new NotImplementedException();
  }

  // quem pediu confirma que recebeu o item (RF20/RN06)
  public void ConfirmRequest()
  {
    throw new NotImplementedException();
  }

  public void CancelRequest()
  {
    throw new NotImplementedException();
  }

  // mesma ideia da RN07: só pedidos pendentes mudam de estado
  public void EnsurePending(string action)
  {
    throw new NotImplementedException();
  }
}
