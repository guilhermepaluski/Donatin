using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Tests.Helpers;

namespace Donatin.Tests.Domain;

public class DonationTests
{
  private static Donation NovaDoacao(DonationMethod method = DonationMethod.Entrega) =>
    TestData.Donation(TestData.Campaign(), method: method);

  [Fact]
  public void NovaDoacao_NasceComoPendente()
  {
    Assert.Equal(DonationStatus.Pendente, NovaDoacao().Status);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  public void Criar_ComQuantidadeInvalida_LancaExcecao(decimal quantity)
  {
    Assert.Throws<ArgumentException>(() => new Donation(quantity, null, DonationMethod.Entrega,
      null, null, null, null, null, Guid.NewGuid(), Guid.NewGuid()));
  }

  [Fact]
  public void Criar_ComColetaSemEndereco_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => new Donation(1, null, DonationMethod.Coleta,
      null, null, null, null, null, Guid.NewGuid(), Guid.NewGuid()));
  }

  [Fact]
  public void Criar_ComColetaECepInvalido_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => new Donation(1, null, DonationMethod.Coleta,
      "123", "Rua", "Bairro", "1", null, Guid.NewGuid(), Guid.NewGuid()));
  }

  [Fact]
  public void Criar_ComEntrega_NaoGuardaEnderecoDoDoador() // LGPD
  {
    var donation = NovaDoacao(DonationMethod.Entrega);

    Assert.Null(donation.DonorCep);
    Assert.Null(donation.DonorStreet);
  }

  [Fact]
  public void Criar_ComColeta_GuardaEnderecoDoDoador()
  {
    var donation = NovaDoacao(DonationMethod.Coleta);

    Assert.Equal("89201000", donation.DonorCep);
  }

  [Fact]
  public void ConfirmDonation_MudaParaConcluida()
  {
    var donation = NovaDoacao();

    donation.ConfirmDonation();

    Assert.Equal(DonationStatus.Concluida, donation.Status);
  }

  [Fact]
  public void CancelDonation_MudaParaCancelada()
  {
    var donation = NovaDoacao();

    donation.CancelDonation();

    Assert.Equal(DonationStatus.Cancelada, donation.Status);
  }

  [Fact]
  public void DoacaoConcluida_NaoPodeSerCancelada() // RN07
  {
    var donation = NovaDoacao();
    donation.ConfirmDonation();

    Assert.Throws<InvalidOperationException>(() => donation.CancelDonation());
  }

  [Fact]
  public void DoacaoCancelada_NaoPodeSerConfirmada() // RN07
  {
    var donation = NovaDoacao();
    donation.CancelDonation();

    Assert.Throws<InvalidOperationException>(() => donation.ConfirmDonation());
  }

  // ---------- RF09: editar a própria doação ----------

  [Fact]
  public void UpdateDonation_Pendente_AtualizaOsDados()
  {
    var donation = NovaDoacao(DonationMethod.Entrega);

    donation.UpdateDonation(5, "  novas obs  ", DonationMethod.Coleta, "89202000", " Rua B ", " Centro ", " 20 ", null, false);

    Assert.Equal(5, donation.Quantity);
    Assert.Equal("novas obs", donation.Notes);
    Assert.Equal(DonationMethod.Coleta, donation.DonationMethod);
    Assert.Equal("89202000", donation.DonorCep);
    Assert.Equal("Rua B", donation.DonorStreet);
  }

  [Fact]
  public void UpdateDonation_DeColetaParaEntrega_ApagaOEnderecoDoDoador() // LGPD
  {
    var donation = NovaDoacao(DonationMethod.Coleta);

    donation.UpdateDonation(2, null, DonationMethod.Entrega, "89201000", "Rua A", "Bairro", "10", null, true);

    Assert.Null(donation.DonorCep);
    Assert.Null(donation.DonorStreet);
    Assert.True(donation.IsAnonymous);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  public void UpdateDonation_ComQuantidadeInvalida_LancaExcecao(decimal quantity)
  {
    var donation = NovaDoacao();

    Assert.Throws<ArgumentException>(() =>
      donation.UpdateDonation(quantity, null, DonationMethod.Entrega, null, null, null, null, null, false));
  }

  [Fact]
  public void UpdateDonation_ParaColetaSemEndereco_LancaExcecao()
  {
    var donation = NovaDoacao(DonationMethod.Entrega);

    Assert.Throws<ArgumentException>(() =>
      donation.UpdateDonation(2, null, DonationMethod.Coleta, null, null, null, null, null, false));
  }

  [Fact]
  public void UpdateDonation_ColetaAnonima_LancaExcecao()
  {
    var donation = NovaDoacao(DonationMethod.Coleta);

    Assert.Throws<ArgumentException>(() =>
      donation.UpdateDonation(2, null, DonationMethod.Coleta, "89201000", "Rua A", "Bairro", "10", null, true));
  }

  [Fact]
  public void UpdateDonation_DoacaoNaoPendente_LancaExcecao() // RN07
  {
    var donation = NovaDoacao();
    donation.ConfirmDonation();

    Assert.Throws<InvalidOperationException>(() =>
      donation.UpdateDonation(5, null, DonationMethod.Entrega, null, null, null, null, null, false));
    Assert.Equal(2, donation.Quantity);
  }
}
