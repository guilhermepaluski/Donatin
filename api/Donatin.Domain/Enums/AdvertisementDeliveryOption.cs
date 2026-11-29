namespace Donatin.Domain.Enums;

// como o item do anúncio chega a quem pediu
// Retirada: quem pediu busca no endereço do anúncio · Entrega: o dono leva até quem pediu
public enum AdvertisementDeliveryOption
{
  Retirada,
  Entrega,
  RetiradaOuEntrega
}
