using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Tests.Helpers;

namespace Donatin.Tests.Domain;

public class AdvertisementTests
{
  private static Advertisement New(AdvertisementDeliveryOption option, string? cep = "89201000", string? street = "Rua XV", string? uf = "SC") =>
    new("Cadeira", "desc", CampaignCategory.Lazer, "cadeira", 3, option, Guid.NewGuid(), null,
        cep, street, "Centro", "100", null, "Joinville", uf);

  [Fact]
  public void NovoAnuncio_ComecaAtivoComTudoDisponivel()
  {
    var advertisement = TestData.Advertisement(quantity: 5);

    Assert.True(advertisement.IsActive);
    Assert.Equal(0, advertisement.DeliveredAmount);
    Assert.Equal(5, advertisement.AvailableAmount);
    Assert.False(advertisement.IsSoldOut);
  }

  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public void Criar_SemTitulo_LancaExcecao(string title)
  {
    Assert.Throws<ArgumentException>(() => new Advertisement(title, "desc", CampaignCategory.Lazer, "cadeira", 1,
      AdvertisementDeliveryOption.Entrega, Guid.NewGuid(), null));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  public void Criar_ComQuantidadeMenorOuIgualAZero_LancaExcecao(decimal quantity)
  {
    Assert.Throws<ArgumentException>(() => TestData.Advertisement(quantity: quantity));
  }

  [Theory]
  [InlineData(AdvertisementDeliveryOption.Retirada)]
  [InlineData(AdvertisementDeliveryOption.RetiradaOuEntrega)]
  public void Criar_ComRetiradaSemEndereco_LancaExcecao(AdvertisementDeliveryOption option)
  {
    Assert.Throws<ArgumentException>(() => New(option, street: null));
  }

  [Fact]
  public void Criar_ComRetiradaECepInvalido_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => New(AdvertisementDeliveryOption.Retirada, cep: "123"));
  }

  [Fact]
  public void Criar_ComRetiradaSemUf_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => New(AdvertisementDeliveryOption.Retirada, uf: null));
  }

  [Fact]
  public void Criar_SoComEntrega_NaoGuardaEndereco() // LGPD: o dono leva o item, ninguém precisa do endereço dele
  {
    var advertisement = New(AdvertisementDeliveryOption.Entrega);

    Assert.Null(advertisement.PickupCep);
    Assert.Null(advertisement.PickupStreet);
    Assert.Null(advertisement.PickupCity);
  }

  [Fact]
  public void AddDelivered_QuandoEntregaTudo_FicaEsgotado()
  {
    var advertisement = TestData.Advertisement(quantity: 3);

    advertisement.AddDelivered(3);

    Assert.Equal(0, advertisement.AvailableAmount);
    Assert.True(advertisement.IsSoldOut);
  }

  [Fact]
  public void AddDelivered_ComQuantidadeNegativa_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => TestData.Advertisement().AddDelivered(-1));
  }

  [Fact]
  public void UpdateAdvertisement_TrocaOsDados()
  {
    var advertisement = TestData.Advertisement();

    advertisement.UpdateAdvertisement("Andador", "Novo texto", CampaignCategory.Higiene, "andador", 4, AdvertisementDeliveryOption.Entrega, null);

    Assert.Equal("Andador", advertisement.Title);
    Assert.Equal(4, advertisement.Quantity);
    Assert.Equal(AdvertisementDeliveryOption.Entrega, advertisement.DeliveryOption);
    Assert.Null(advertisement.PickupStreet); // passou a ser só entrega: o endereço some
  }

  [Fact]
  public void UpdateAdvertisement_QuantidadeMenorQueOJaEntregue_LancaExcecao()
  {
    var advertisement = TestData.Advertisement(quantity: 5);
    advertisement.AddDelivered(3);

    Assert.Throws<ArgumentException>(() =>
      advertisement.UpdateAdvertisement("Cadeira", "desc", CampaignCategory.Lazer, "cadeira", 2, AdvertisementDeliveryOption.Entrega, null));
  }

  [Fact]
  public void UpdateAdvertisement_AnuncioEncerrado_LancaInvalidOperationException()
  {
    var advertisement = TestData.Advertisement();
    advertisement.CloseAdvertisement();

    Assert.Throws<InvalidOperationException>(() =>
      advertisement.UpdateAdvertisement("Cadeira", "desc", CampaignCategory.Lazer, "cadeira", 2, AdvertisementDeliveryOption.Entrega, null));
  }
}
