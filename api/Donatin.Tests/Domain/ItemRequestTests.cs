using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Tests.Helpers;

namespace Donatin.Tests.Domain;

public class ItemRequestTests
{
  private static ItemRequest New(DonationMethod method, decimal quantity = 1, string? street = "Rua A", string? cep = "89201000") =>
    new(quantity, "  obs  ", method, cep, street, "Bairro", "10", null, Guid.NewGuid(), Guid.NewGuid());

  [Fact]
  public void NovoPedido_NascePendente()
  {
    var request = New(DonationMethod.Coleta);

    Assert.Equal(DonationStatus.Pendente, request.Status);
    Assert.Equal("obs", request.Notes);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-2)]
  public void Criar_ComQuantidadeMenorOuIgualAZero_LancaExcecao(decimal quantity)
  {
    Assert.Throws<ArgumentException>(() => New(DonationMethod.Coleta, quantity));
  }

  [Fact]
  public void Criar_NaEntregaSemEndereco_LancaExcecao() // o dono precisa saber para onde levar
  {
    Assert.Throws<ArgumentException>(() => New(DonationMethod.Entrega, street: null));
  }

  [Fact]
  public void Criar_NaEntregaComCepInvalido_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => New(DonationMethod.Entrega, cep: "1"));
  }

  [Fact]
  public void Criar_NaRetirada_NaoGuardaOEndereco() // LGPD
  {
    var request = New(DonationMethod.Coleta);

    Assert.Null(request.RequesterCep);
    Assert.Null(request.RequesterStreet);
  }

  [Fact]
  public void MarkAsDelivered_GuardaQuandoODonoEntregou()
  {
    var request = New(DonationMethod.Coleta);

    request.MarkAsDelivered();

    Assert.True(request.IsDelivered);
    Assert.NotNull(request.DeliveredAt);
    Assert.Equal(DonationStatus.Pendente, request.Status);
  }

  [Fact]
  public void MarkAsDelivered_DuasVezes_LancaExcecao()
  {
    var request = New(DonationMethod.Coleta);
    request.MarkAsDelivered();

    Assert.Throws<InvalidOperationException>(request.MarkAsDelivered);
  }

  [Fact]
  public void ConfirmRequest_DepoisDaEntregaMarcada_ConcluiOPedido()
  {
    var request = New(DonationMethod.Coleta);
    request.MarkAsDelivered();

    request.ConfirmRequest();

    Assert.Equal(DonationStatus.Concluida, request.Status);
  }

  [Fact]
  public void ConfirmRequest_SemODonoMarcarAEntrega_LancaExcecao()
  {
    var request = New(DonationMethod.Coleta);

    var ex = Assert.Throws<InvalidOperationException>(request.ConfirmRequest);

    Assert.Equal("Aguarde o dono do anúncio marcar o item como entregue.", ex.Message);
    Assert.Equal(DonationStatus.Pendente, request.Status);
  }

  [Fact]
  public void CancelRequest_CancelaOPedido()
  {
    var request = New(DonationMethod.Coleta);

    request.CancelRequest();

    Assert.Equal(DonationStatus.Cancelada, request.Status);
  }

  [Fact]
  public void PedidoConcluido_NaoPodeSerCancelado()
  {
    var request = New(DonationMethod.Coleta);
    request.MarkAsDelivered();
    request.ConfirmRequest();

    Assert.Throws<InvalidOperationException>(request.CancelRequest);
  }

  [Fact]
  public void Agendamento_DoPedido_NasceConfirmadoESemDoacao()
  {
    var request = TestData.ItemRequest(TestData.Advertisement());

    var schedule = Schedule.ForItemRequest(request.Id, TestData.Future);

    Assert.Equal(request.Id, schedule.ItemRequestId);
    Assert.Null(schedule.DonationId);
    Assert.Equal(ScheduleStatus.Confirmado, schedule.Status);
  }

  [Fact]
  public void Notificacao_DoPedido_ApontaParaOPedido()
  {
    var requestId = Guid.NewGuid();

    var notification = Notification.ForItemRequest(NotificationType.DoacaoRecebida, "Novo pedido", Guid.NewGuid(), requestId);

    Assert.Equal(requestId, notification.ItemRequestId);
    Assert.Null(notification.DonationId);
  }
}
