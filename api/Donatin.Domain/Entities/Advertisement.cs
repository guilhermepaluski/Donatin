using Donatin.Domain.Enums;
using System.Text.RegularExpressions;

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
  public ReceiveOption ReceiveOption { get; private set; } // Coleta: quem pedir busca · Entrega: o dono leva
  public string? ImageUrl { get; private set; }
  public bool IsActive { get; private set; }
  public DateTime CreatedAt { get; private set; }

  // endereço de retirada (só é exigido na coleta, quando quem pede vai buscar o item)
  public string? PickupCep { get; private set; }
  public string? PickupStreet { get; private set; }
  public string? PickupNeighborhood { get; private set; }
  public string? PickupNumber { get; private set; }
  public string? PickupComplement { get; private set; }
  public string? PickupCity { get; private set; }
  public string? PickupUf { get; private set; }

  // propriedades CALCULADAS (não vão para o banco)
  public decimal AvailableAmount => Quantity - DeliveredAmount;
  public bool IsSoldOut => DeliveredAmount >= Quantity;

  // User FK (dono do anúncio)
  public Guid UserId { get; private set; }
  public User? User { get; private set; }

  private Advertisement()
  { }

  public Advertisement(string title, string description, CampaignCategory category, string item, decimal quantity, ReceiveOption receiveOption, Guid userId, string? imageUrl, string? pickupCep = null, string? pickupStreet = null, string? pickupNeighborhood = null, string? pickupNumber = null, string? pickupComplement = null, string? pickupCity = null, string? pickupUf = null)
  {
    Id = Guid.NewGuid();
    UserId = userId;
    IsActive = true;
    DeliveredAmount = 0;
    CreatedAt = DateTime.UtcNow;

    SetDetails(title, description, category, item, quantity, receiveOption, imageUrl, pickupCep, pickupStreet, pickupNeighborhood, pickupNumber, pickupComplement, pickupCity, pickupUf);
  }

  // PUT é uma troca completa dos dados (mesmas regras da criação)
  public void UpdateAdvertisement(string title, string description, CampaignCategory category, string item, decimal quantity, ReceiveOption receiveOption, string? imageUrl, string? pickupCep = null, string? pickupStreet = null, string? pickupNeighborhood = null, string? pickupNumber = null, string? pickupComplement = null, string? pickupCity = null, string? pickupUf = null)
  {
    if (!IsActive)
      throw new InvalidOperationException("Não é possível editar um anúncio encerrado.");

    if (quantity < DeliveredAmount)
      throw new ArgumentException("A quantidade não pode ser menor que o que já foi entregue.", nameof(quantity));

    SetDetails(title, description, category, item, quantity, receiveOption, imageUrl, pickupCep, pickupStreet, pickupNeighborhood, pickupNumber, pickupComplement, pickupCity, pickupUf);
  }

  // chamado quando o dono confirma que entregou um pedido
  public void AddDelivered(decimal amount)
  {
    if (amount <= 0)
      throw new ArgumentException("A quantidade entregue deve ser positiva.", nameof(amount));

    DeliveredAmount += amount;
  }

  public void CloseAdvertisement()
  {
    IsActive = false;
  }

  private void SetDetails(string title, string description, CampaignCategory category, string item, decimal quantity, ReceiveOption receiveOption, string? imageUrl, string? cep, string? street, string? neighborhood, string? number, string? complement, string? city, string? uf)
  {
    if (string.IsNullOrWhiteSpace(title))
      throw new ArgumentException("O título é obrigatório.", nameof(title));

    if (quantity <= 0)
      throw new ArgumentException("A quantidade disponível deve ser maior que zero.", nameof(quantity));

    var needsAddress = receiveOption != ReceiveOption.Entrega; // na coleta, quem pede precisa saber onde buscar
    if (needsAddress)
      ValidatePickupAddress(cep, street, neighborhood, number, city, uf);

    Title = title.Trim();
    Description = description.Trim();
    Category = category;
    Item = item.Trim();
    Quantity = quantity;
    ReceiveOption = receiveOption;
    ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();

    // só guarda o endereço quando ele é usado (LGPD)
    PickupCep = needsAddress ? cep : null;
    PickupStreet = needsAddress ? street!.Trim() : null;
    PickupNeighborhood = needsAddress ? neighborhood!.Trim() : null;
    PickupNumber = needsAddress ? number!.Trim() : null;
    PickupComplement = needsAddress && !string.IsNullOrWhiteSpace(complement) ? complement.Trim() : null;
    PickupCity = needsAddress ? city!.Trim() : null;
    PickupUf = needsAddress ? uf!.ToUpperInvariant() : null;
  }

  private static void ValidatePickupAddress(string? cep, string? street, string? neighborhood, string? number, string? city, string? uf)
  {
    string?[] required = [street, neighborhood, number, city];
    if (required.Any(string.IsNullOrWhiteSpace))
      throw new ArgumentException("Informe rua, bairro, número e cidade do endereço de retirada.");

    if (cep is null || !Regex.IsMatch(cep, @"^\d{8}$", RegexOptions.None, TimeSpan.FromMilliseconds(100)))
      throw new ArgumentException("Informe o CEP do endereço de retirada (8 dígitos).");

    if (uf is null || uf.Trim().Length != 2)
      throw new ArgumentException("Informe o estado do endereço de retirada (ex.: SC).");
  }
}
