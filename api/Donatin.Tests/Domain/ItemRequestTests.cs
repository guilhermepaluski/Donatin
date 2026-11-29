using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Tests.Helpers;

namespace Donatin.Tests.Domain;

public class ItemRequestTests
{
  private static ItemRequest New(ItemRequestMethod method, decimal quantity = 1, string? street = "Rua A", string? cep = "89201000") =>
    new(quantity, "  obs  ", method, cep, street, "Bairro", "10", null, Guid.NewGuid(), Guid.NewGuid());

  [Fact]
  public void NovoPedido_NascePendente()
  {
    var request = New(ItemRequestMethod.Retirada);

    Assert.Equal(ItemRequestStatus.Pendente, request.Status);
    Assert.Equal("obs", request.Notes);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-2)]
  public void Criar_ComQuantidadeMenorOuIgualAZero_LancaExcecao(decimal quantity)
  {
    Assert.Throws<ArgumentException>(() => New(ItemRequestMethod.Retirada, quantity));
  }

  [Fact]
  public void Criar_NaEntregaSemEndereco_LancaExcecao() // o dono precisa saber para onde levar
  {
    Assert.Throws<ArgumentException>(() => New(ItemRequestMethod.Entrega, street: null));
  }

  [Fact]
  public void Criar_NaEntregaComCepInvalido_LancaExcecao()
  {
    Assert.Throws<ArgumentException>(() => New(ItemRequestMethod.Entrega, cep: "1"));
  }

  [Fact]
  public void Criar_NaRetirada_NaoGuardaOEndereco() // LGPD
  {
    var request = New(ItemRequestMethod.Retirada);

    Assert.Null(request.RequesterCep);
    Assert.Null(request.RequesterStreet);
  }

  [Fact]
  public void ConfirmRequest_ConcluiOPedido()
  {
    var request = New(ItemRequestMethod.Retirada);

    request.ConfirmRequest();

    Assert.Equal(ItemRequestStatus.Concluido, request.Status);
  }

  [Fact]
  public void CancelRequest_CancelaOPedido()
  {
    var request = New(ItemRequestMethod.Retirada);

    request.CancelRequest();

    Assert.Equal(ItemRequestStatus.Cancelado, request.Status);
  }

  [Fact]
  public void PedidoConcluido_NaoPodeSerCancelado()
  {
    var request = New(ItemRequestMethod.Retirada);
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

    var notification = Notification.ForItemRequest(NotificationType.PedidoRecebido, "Novo pedido", Guid.NewGuid(), requestId);

    Assert.Equal(requestId, notification.ItemRequestId);
    Assert.Null(notification.DonationId);
  }
}
