using Donatin.Api.Controllers;
using Donatin.Api.DTOs.ItemRequestDTOs;
using Donatin.Api.DTOs.ScheduleDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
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

  private Advertisement ExistingAdvertisement(AdvertisementDeliveryOption option = AdvertisementDeliveryOption.Retirada, decimal quantity = 10)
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
    Assert.Equal(ItemRequestMethod.Retirada, created.DeliveryMethod); // o anúncio só tem retirada
    _requests.Verify(r => r.AddWithScheduleAsync(
      It.Is<ItemRequest>(req => req.UserId == _requesterId),
      It.Is<Schedule>(s => s.ItemRequestId != null && s.DonationId == null)), Times.Once);
    VerifyNotified(_ownerId, NotificationType.PedidoRecebido);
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
    var advertisement = ExistingAdvertisement(AdvertisementDeliveryOption.RetiradaOuEntrega);

    var result = await ControllerLoggedAs(_requesterId).Create(Dto(advertisement.Id));

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Create_EntregaComEndereco_UsaOMetodoEscolhido()
  {
    var advertisement = ExistingAdvertisement(AdvertisementDeliveryOption.RetiradaOuEntrega);
    var dto = Dto(advertisement.Id) with
    {
      DeliveryMethod = ItemRequestMethod.Entrega,
      RequesterCep = "89201000", RequesterStreet = "Rua A", RequesterNeighborhood = "Bairro", RequesterNumber = "10"
    };

    var result = await ControllerLoggedAs(_requesterId).Create(dto);

    var created = Assert.IsType<ItemRequestResponseDTO>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    Assert.Equal(ItemRequestMethod.Entrega, created.DeliveryMethod);
    Assert.Equal("Rua A, 10 - Bairro", created.RequesterAddress);
  }

  [Fact]
  public async Task Create_EntregaSemEndereco_RetornaBadRequest()
  {
    var advertisement = ExistingAdvertisement(AdvertisementDeliveryOption.Entrega);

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
    Assert.IsType<UnauthorizedObjectResult>((await controller.ConfirmReceipt(id)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.Cancel(id)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.RefuseSchedule(id, null)).Result);
    Assert.IsType<UnauthorizedObjectResult>((await controller.Reschedule(id, new ItemRequestRescheduleDTO())).Result);
  }

  // ---------- POST /{id}/confirm ----------

  [Fact]
  public async Task Confirm_PorQuemPediu_ConcluiEDaBaixaNoEstoque() // RF20/RN06: o receptor confirma
  {
    var request = ExistingRequest(quantity: 3);

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal(ItemRequestStatus.Concluido, request.Status);
    Assert.Equal(3, request.Advertisement!.DeliveredAmount);
    VerifyNotified(_ownerId, NotificationType.PedidoConcluido);
    _requests.Verify(r => r.SaveChangesAsync(), Times.Once);
  }

  [Fact]
  public async Task Confirm_PeloDonoDoAnuncio_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_ownerId).ConfirmReceipt(request.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    Assert.Equal(ItemRequestStatus.Pendente, request.Status);
  }

  [Fact]
  public async Task Confirm_SemItensSuficientes_RetornaBadRequest() // outro pedido já levou o que restava
  {
    var request = ExistingRequest(quantity: 2, advertisementQuantity: 2);
    request.Advertisement!.AddDelivered(1);

    var result = await ControllerLoggedAs(_requesterId).ConfirmReceipt(request.Id);

    Assert.IsType<BadRequestObjectResult>(result.Result);
    Assert.Equal(ItemRequestStatus.Pendente, request.Status);
  }

  [Fact]
  public async Task Confirm_PedidoJaConcluido_RetornaBadRequest()
  {
    var request = ExistingRequest();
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
    Assert.Equal(ItemRequestStatus.Cancelado, request.Status);
    Assert.Equal(ScheduleStatus.Recusado, request.Schedule!.Status);
    Assert.Equal("Pedido cancelado.", request.Schedule.CancellationReason);
    VerifyNotified(_ownerId, NotificationType.PedidoCancelado);
  }

  [Fact]
  public async Task Cancel_PeloDono_NotificaQuemPediu()
  {
    var request = ExistingRequest();

    await ControllerLoggedAs(_ownerId).Cancel(request.Id);

    VerifyNotified(_requesterId, NotificationType.PedidoCancelado);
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

  // ---------- agendamento: o dono recusa a data, quem pediu propõe outra ----------

  [Fact]
  public async Task RefuseSchedule_PeloDono_RecusaComMotivoENotificaQuemPediu()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_ownerId).RefuseSchedule(request.Id, new ScheduleRefuseDTO { Reason = "Vou viajar" });

    Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal(ScheduleStatus.Recusado, request.Schedule!.Status);
    Assert.Equal("Vou viajar", request.Schedule.CancellationReason);
    _notifications.Verify(r => r.AddAsync(It.Is<Notification>(n =>
      n.UserId == _requesterId && n.Type == NotificationType.ReagendamentoSolicitado && n.Content.Contains("Motivo: Vou viajar"))), Times.Once);
  }

  [Fact]
  public async Task RefuseSchedule_PorQuemPediu_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_requesterId).RefuseSchedule(request.Id, null);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
  }

  [Fact]
  public async Task RefuseSchedule_DuasVezes_RetornaBadRequest()
  {
    var request = ExistingRequest();
    request.Schedule!.RefuseSchedule(null);

    var result = await ControllerLoggedAs(_ownerId).RefuseSchedule(request.Id, null);

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task RefuseSchedule_PedidoInexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_ownerId).RefuseSchedule(Guid.NewGuid(), null);

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  [Fact]
  public async Task Reschedule_PorQuemPediu_VoltaParaConfirmadoENotificaODono()
  {
    var request = ExistingRequest();
    request.Schedule!.RefuseSchedule("Não posso");
    var newDate = DateTime.UtcNow.AddDays(3);

    var result = await ControllerLoggedAs(_requesterId).Reschedule(request.Id, new ItemRequestRescheduleDTO { ScheduleDate = newDate });

    Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal(ScheduleStatus.Confirmado, request.Schedule.Status);
    Assert.Equal(newDate, request.Schedule.ScheduleDate);
    VerifyNotified(_ownerId, NotificationType.Reagendado);
  }

  [Fact]
  public async Task Reschedule_PeloDono_RetornaForbidden()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_ownerId).Reschedule(request.Id, new ItemRequestRescheduleDTO { ScheduleDate = TestData.Future });

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
  }

  [Fact]
  public async Task Reschedule_PedidoConcluido_RetornaBadRequest()
  {
    var request = ExistingRequest();
    request.ConfirmRequest();

    var result = await ControllerLoggedAs(_requesterId).Reschedule(request.Id, new ItemRequestRescheduleDTO { ScheduleDate = TestData.Future });

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Reschedule_ParaODataNoPassado_RetornaBadRequest()
  {
    var request = ExistingRequest();

    var result = await ControllerLoggedAs(_requesterId).Reschedule(request.Id, new ItemRequestRescheduleDTO { ScheduleDate = DateTime.UtcNow.AddHours(-1) });

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }
}
