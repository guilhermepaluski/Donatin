using Donatin.Api.Controllers;
using Donatin.Api.DTOs.ItemRequestDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Donatin.Tests.Controllers;

public class ItemRequestsControllerTests
{
  private readonly Mock<IItemRequestRepository> _requests = new();
  private readonly Mock<IAdvertisementRepository> _advertisements = new();
  private readonly Mock<INotificationRepository> _notifications = new();

  private readonly Guid _ownerId = Guid.NewGuid();     // dono do anúncio (tem o item)
  private readonly Guid _requesterId = Guid.NewGuid(); // quem pediu

  private ItemRequestsController ControllerLoggedAs(Guid userId)
  {
    var controller = new ItemRequestsController(_requests.Object, _advertisements.Object, _notifications.Object);
    TestData.LoginAs(controller, userId);
    return controller;
  }

  private Advertisement ExistingAdvertisement(ReceiveOption option = ReceiveOption.Coleta, decimal quantity = 10)
  {
    var advertisement = TestData.Advertisement(_ownerId, option, quantity);
    _advertisements.Setup(r => r.GetAdvertisementByIdAsync(advertisement.Id)).ReturnsAsync(advertisement);
    return advertisement;
  }

  private ItemRequest ExistingRequest(decimal quantity = 2, decimal advertisementQuantity = 10)
  {
    var request = TestData.ItemRequest(TestData.Advertisement(_ownerId, quantity: advertisementQuantity), _requesterId, quantity);
    _requests.Setup(r => r.GetRequestByIdAsync(request.Id)).ReturnsAsync(request);
    return request;
  }

  private static ItemRequestCreateDTO Dto(Guid advertisementId, decimal quantity = 2) => new()
  {
    AdvertisementId = advertisementId,
    Quantity = quantity,
    ScheduleDate = TestData.Future
  };

  private void VerifyNotified(Guid recipientId, NotificationType type) =>
    _notifications.Verify(r => r.AddAsync(It.Is<Notification>(n => n.UserId == recipientId && n.Type == type)), Times.Once);

  // ---------- POST /item-requests ----------

  [Fact]
  public async Task Create_PedidoValido_SalvaComAgendamentoENotificaODono()
  {
    var advertisement = ExistingAdvertisement();

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id));

    var created = Assert.IsType<ItemRequestResponseDTO>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    Assert.Equal(DonationMethod.Coleta, created.DonationMethod); // o anúncio só tem coleta
    _requests.Verify(r => r.AddWithScheduleAsync(
      It.Is<ItemRequest>(req => req.UserId == _requesterId),
      It.Is<Schedule>(s => s.ItemRequestId != null && s.DonationId == null)), Times.Once);
    VerifyNotified(_ownerId, NotificationType.DoacaoRecebida);
  }

  [Fact]
  public async Task Create_AnuncioInexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_requesterId).Create(Dto(Guid.NewGuid()));

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  [Fact]
  public async Task Create_ProprioAnuncio_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement();

    var result = await ControllerLoggedAs(_ownerId).Create(Dto(advertisement.Id));

    Assert.IsType<BadRequestObjectResult>(result.Result);
    _requests.Verify(r => r.AddWithScheduleAsync(It.IsAny<ItemRequest>(), It.IsAny<Schedule>()), Times.Never);
  }

  [Fact]
  public async Task Create_AnuncioEncerrado_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement();
    advertisement.CloseAdvertisement();

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id));

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Create_ItemEsgotado_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement(quantity: 1);
    advertisement.AddDelivered(1);

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id, quantity: 1));

    var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
    Assert.Contains("Este item esgotou.", badRequest.Value!.ToString());
  }

  [Fact]
  public async Task Create_MaisDoQueODisponivel_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement(quantity: 3);

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id, quantity: 4));

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Create_RetiradaOuEntregaSemEscolher_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement(ReceiveOption.ColetaOuEntrega);

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id));

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Create_EntregaComEndereco_UsaOMetodoEscolhido()
  {
    var advertisement = ExistingAdvertisement(ReceiveOption.ColetaOuEntrega);
    var dto = Dto(advertisement.Id) with
    {
      DonationMethod = DonationMethod.Entrega,
      RequesterCep = "89201000", RequesterStreet = "Rua A", RequesterNeighborhood = "Bairro", RequesterNumber = "10"
    };

    var result = await ControllerLoggedAs(_requesterId).Create(dto);

    var created = Assert.IsType<ItemRequestResponseDTO>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    Assert.Equal(DonationMethod.Entrega, created.DonationMethod);
    Assert.Equal("Rua A, 10 - Bairro", created.RequesterAddress);
  }

  [Fact]
  public async Task Create_EntregaSemEndereco_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement(ReceiveOption.Entrega);

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id));

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Create_DataNoPassado_RetornaBadRequest() // RN04 vale para os pedidos também
  {
    var advertisement = ExistingAdvertisement();
    var dto = Dto(advertisement.Id) with { ScheduleDate = DateTime.UtcNow.AddHours(-1) };

    var result = await ControllerLoggedAs(_requesterId).Create(dto);

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  // ---------- GETs ----------

  [Fact]
  public async Task GetMine_RetornaOsPedidosDoUsuarioLogado()
  {
    _requests.Setup(r => r.GetRequestByUserIdAsync(_requesterId)).ReturnsAsync([TestData.ItemRequest(TestData.Advertisement(_ownerId), _requesterId)]);

    var result = await ControllerLoggedAs(_requesterId).GetMine();

    var ok = Assert.IsType<OkObjectResult>(result.Result);
    var dto = Assert.Single(Assert.IsAssignableFrom<IEnumerable<ItemRequestResponseDTO>>(ok.Value));
    Assert.Equal("Requester", dto.ViewerRole);
    Assert.NotNull(dto.ScheduleId);
    Assert.Equal("Rua XV, 100 - Centro - Joinville/SC", dto.PickupAddress); // na retirada, quem pediu vê onde buscar
  }

  [Fact]
  public async Task GetByAdvertisement_PeloDono_RetornaOsPedidos()
  {
    var advertisement = ExistingAdvertisement();
    _requests.Setup(r => r.GetRequestByAdvertisementIdAsync(advertisement.Id)).ReturnsAsync([TestData.ItemRequest(advertisement, _requesterId)]);

    var result = await ControllerLoggedAs(_ownerId).GetByAdvertisement(advertisement.Id);

    var ok = Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal("Owner", Assert.Single(Assert.IsAssignableFrom<IEnumerable<ItemRequestResponseDTO>>(ok.Value)).ViewerRole);
  }

  [Fact]
  public async Task GetByAdvertisement_PorOutroUsuario_RetornaForbidden()
  {
    var advertisement = ExistingAdvertisement();

    var result = await ControllerLoggedAs(_requesterId).GetByAdvertisement(advertisement.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
  }

  [Fact]
  public async Task GetByAdvertisement_AnuncioInexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_ownerId).GetByAdvertisement(Guid.NewGuid());

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  [Fact]
  public async Task GetById_PorQuemPediuOuPeloDono_RetornaOk()
  {
    var request = ExistingRequest();

    Assert.IsType<OkObjectResult>((await ControllerLoggedAs(_requesterId).GetById(request.Id)).Result);
    Assert.IsType<OkObjectResult>((await ControllerLoggedAs(_ownerId).GetById(request.Id)).Result);
  }

  [Fact]
  public async Task GetById_PorTerceiro_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(Guid.NewGuid()).GetById(request.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
  }

  [Fact]
  public async Task GetById_Inexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_requesterId).GetById(Guid.NewGuid());

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  [Fact]
  public async Task TodosOsEndpoints_SemLogin_RetornamUnauthorized()
  {
    var controller = new ItemRequestsController(_requests.Object, _advertisements.Object, _notifications.Object);
    TestData.LoginWithClaim(controller, null);
    var id = Guid.NewGuid();

    Assert.IsType<UnauthorizedObjectResult>((await controller.GetMine()).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.GetByAdvertisement(id)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.GetById(id)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.Create(Dto(id))).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.MarkAsDelivered(id)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.ConfirmReceipt(id)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.Cancel(id)).Result);
  }

  // ---------- POST /{id}/deliver ----------

  [Fact]
  public async Task Deliver_PeloDono_MarcaAEntregaENotificaQuemPediu()
  {
    var request = ExistingRequest(quantity: 3);

    var result = await ControllerLoggedAs(_ownerId).MarkAsDelivered(request.Id);

    Assert.NotNull(Assert.IsType<ItemRequestResponseDTO>(Assert.IsType<OkObjectResult>(result.Result).Value).DeliveredAt);
    Assert.Equal(DonationStatus.Pendente, request.Status);
    Assert.Equal(0, request.Advertisement!.DeliveredAmount);
    VerifyNotified(_requesterId, NotificationType.Lembrete);
    _requests.Verify(r => r.SaveChangesAsync(), Times.Once);
  }

  [Fact]
  public async Task Deliver_PorQuemPediu_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_requesterId).MarkAsDelivered(request.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    Assert.False(request.IsDelivered);
  }

  [Fact]
  public async Task Deliver_DuasVezes_RetornaBadRequest()
  {
    var request = ExistingRequest();
    request.MarkAsDelivered();

    var result = await ControllerLoggedAs(_ownerId).MarkAsDelivered(request.Id);

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Deliver_Inexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_ownerId).MarkAsDelivered(Guid.NewGuid());

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  // ---------- POST /{id}/confirm ----------

  [Fact]
  public async Task Confirm_SemODonoMarcarAEntrega_RetornaBadRequestENaoMexeNoEstoque()
  {
    var request = ExistingRequest(quantity: 3);

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
    Assert.Contains("Aguarde o dono do anúncio marcar o item como entregue.", badRequest.Value!.ToString());
    Assert.Equal(DonationStatus.Pendente, request.Status);
    Assert.Equal(0, request.Advertisement!.DeliveredAmount);
    _requests.Verify(r => r.SaveChangesAsync(), Times.Never);
  }

  [Fact]
  public async Task Confirm_PorQuemPediu_ConcluiEDaBaixaNoEstoque() // RF20/RN06: o receptor confirma
  {
    var request = ExistingRequest(quantity: 3);
    request.MarkAsDelivered();

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal(DonationStatus.Concluida, request.Status);
    Assert.Equal(3, request.Advertisement!.DeliveredAmount);
    VerifyNotified(_ownerId, NotificationType.DoacaoConcluida);
    _requests.Verify(r => r.SaveChangesAsync(), Times.Once);
  }

  [Fact]
  public async Task Confirm_PeloDonoDoAnuncio_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_ownerId).ConfirmReceipt(request.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    Assert.Equal(DonationStatus.Pendente, request.Status);
  }

  [Fact]
  public async Task Confirm_SemItensSuficientes_RetornaBadRequest() // outro pedido já levou o que restava
  {
    var request = ExistingRequest(quantity: 2, advertisementQuantity: 2);
    request.MarkAsDelivered();
    request.Advertisement!.AddDelivered(1);

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    Assert.IsType<BadRequestObjectResult>(result.Result);
    Assert.Equal(DonationStatus.Pendente, request.Status);
  }

  [Fact]
  public async Task Confirm_OutraConfirmacaoAoMesmoTempo_RetornaConflict()
  {
    var request = ExistingRequest();
    request.MarkAsDelivered();
    _requests.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateConcurrencyException("o estoque mudou"));

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    Assert.IsType<ConflictObjectResult>(result.Result);
  }

  [Fact]
  public async Task Confirm_PedidoJaConcluido_RetornaBadRequest()
  {
    var request = ExistingRequest();
    request.MarkAsDelivered();
    request.ConfirmRequest();

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Confirm_Inexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(Guid.NewGuid());

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  // ---------- POST /{id}/cancel ----------

  [Fact]
  public async Task Cancel_PorQuemPediu_CancelaRecusaOAgendamentoENotificaODono()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_requesterId).Cancel(request.Id);

    Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal(DonationStatus.Cancelada, request.Status);
    Assert.Equal(ScheduleStatus.Recusado, request.Schedule!.Status);
    Assert.Equal("Pedido cancelado.", request.Schedule.CancellationReason);
    VerifyNotified(_ownerId, NotificationType.DoacaoCancelada);
  }

  [Fact]
  public async Task Cancel_PeloDono_NotificaQuemPediu()
  {
    var request = ExistingRequest();

    await ControllerLoggedAs(_ownerId).Cancel(request.Id);

    VerifyNotified(_requesterId, NotificationType.DoacaoCancelada);
  }

  [Fact]
  public async Task Cancel_PorTerceiro_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(Guid.NewGuid()).Cancel(request.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
  }

  [Fact]
  public async Task Cancel_PedidoJaCancelado_RetornaBadRequest()
  {
    var request = ExistingRequest();
    request.CancelRequest();

    var result = await ControllerLoggedAs(_requesterId).Cancel(request.Id);

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }
}
