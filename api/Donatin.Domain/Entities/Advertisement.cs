using Donatin.Domain.Enums;

namespace Donatin.Domain.Entities;

// Anúncio: quem TEM um item oferece para quem precisar (o contrário da campanha)
public class Advertisement
{
  public Guid Id { get; private set; }
  public string Title { get; private set; } = string.Empty;
  public string Description { get; private set; } = string.Empty;
  public CampaignCategory Category { get; private set; }
  public string Item { get; private set; } = string.Empty;
  public decimal Quantity { get; private set; }         // quantidade oferecida
  public decimal DeliveredAmount { get; private set; }  // quanto já foi entregue (pedidos confirmados)
  public AdvertisementDeliveryOption DeliveryOption { get; private set; }
  public string? ImageUrl { get; private set; }
  public bool IsActive { get; private set; }
  public DateTime CreatedAt { get; private set; }

  // endereço de retirada (só é exigido quando quem pede vai buscar o item)
  public string? PickupCep { get; private set; }
  public string? PickupStreet { get; private set; }
  public string? PickupNeighborhood { get; private set; }
  public string? PickupNumber { get; private set; }
  public string? PickupComplement { get; private set; }
  public string? PickupCity { get; private set; }
  public string? PickupUf { get; private set; }

  // propriedades CALCULADAS (não vão para o banco)
  public decimal AvailableAmount => 0;
  public bool IsSoldOut => false;

  // User FK (dono do anúncio)
  public Guid UserId { get; private set; }
  public User? User { get; private set; }

  private Advertisement()
  { }

  public Advertisement(string title, string description, CampaignCategory category, string item, decimal quantity, AdvertisementDeliveryOption deliveryOption, Guid userId, string? imageUrl, string? pickupCep = null, string? pickupStreet = null, string? pickupNeighborhood = null, string? pickupNumber = null, string? pickupComplement = null, string? pickupCity = null, string? pickupUf = null)
  {
    throw new NotImplementedException();
  }

  // PUT é uma troca completa dos dados (mesmas regras da criação)
  public void UpdateAdvertisement(string title, string description, CampaignCategory category, string item, decimal quantity, AdvertisementDeliveryOption deliveryOption, string? imageUrl, string? pickupCep = null, string? pickupStreet = null, string? pickupNeighborhood = null, string? pickupNumber = null, string? pickupComplement = null, string? pickupCity = null, string? pickupUf = null)
  {
    throw new NotImplementedException();
  }

  // chamado quando o dono confirma que entregou um pedido
  public void AddDelivered(decimal amount)
  {
    throw new NotImplementedException();
  }

  public void CloseAdvertisement()
  {
    throw new NotImplementedException();
  }
}
