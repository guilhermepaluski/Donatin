using Donatin.Api.Controllers;
using Donatin.Api.DTOs;
using Donatin.Api.DTOs.AdvertisementDTOs;
using Donatin.Domain.Common;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Donatin.Tests.Controllers;

public class AdvertisementsControllerTests
{
  private readonly Mock<IAdvertisementRepository> _advertisements = new();
  private readonly Guid _ownerId = Guid.NewGuid();

  private AdvertisementsController ControllerLoggedAs(Guid userId)
  {
    var controller = new AdvertisementsController(_advertisements.Object);
    TestData.LoginAs(controller, userId);
    return controller;
  }

  private AdvertisementsController ControllerWithoutLogin()
  {
    var controller = new AdvertisementsController(_advertisements.Object);
    TestData.LoginWithClaim(controller, null);
    return controller;
  }

  private static AdvertisementCreateDTO CreateDto() => new()
  {
    Title = "Cadeira de rodas",
    Description = "Usada, em bom estado",
    Category = CampaignCategory.Lazer,
    Item = "cadeira de rodas",
    Quantity = 1,
    ReceiveOption = ReceiveOption.Entrega
  };

  private static AdvertisementUpdateDTO UpdateDto(decimal quantity = 3) => new()
  {
    Title = "Andador",
    Description = "Novo texto",
    Category = CampaignCategory.Higiene,
    Item = "andador",
    Quantity = quantity,
    ReceiveOption = ReceiveOption.Entrega
  };

  private Advertisement Existing()
  {
    var advertisement = TestData.Advertisement(_ownerId);
    _advertisements.Setup(r => r.GetAdvertisementByIdAsync(advertisement.Id)).ReturnsAsync(advertisement);
    return advertisement;
  }

  // ---------- GETs públicos ----------

  [Fact]
  public async Task GetAvailable_RepassaFiltrosEPaginaERetornaAPagina()
  {
    _advertisements.Setup(r => r.SearchAvailablePageAsync(CampaignCategory.Lazer, "cadeira", 1, 30))
      .ReturnsAsync(new PagedResult<Advertisement>([TestData.Advertisement(), TestData.Advertisement()], 2));

    var result = await ControllerWithoutLogin().GetAvailable(CampaignCategory.Lazer, "cadeira", 1, 30);

    var dto = Assert.IsType<PagedResponseDTO<AdvertisementResponseDTO>>(Assert.IsType<OkObjectResult>(result.Result).Value);
    Assert.Equal(2, dto.Items.Count());
    Assert.Equal(2, dto.TotalCount);
    Assert.Equal(1, dto.TotalPages);
  }

  [Theory]
  [InlineData(0, 0, 1, 1)]
  [InlineData(-3, 500, 1, 50)]
  public async Task GetAvailable_PaginaOuTamanhoForaDoLimite_AjustaOsValores(int page, int pageSize, int expectedPage, int expectedPageSize)
  {
    _advertisements.Setup(r => r.SearchAvailablePageAsync(null, null, It.IsAny<int>(), It.IsAny<int>()))
      .ReturnsAsync(new PagedResult<Advertisement>([], 0));

    await ControllerWithoutLogin().GetAvailable(null, null, page, pageSize);

    _advertisements.Verify(r => r.SearchAvailablePageAsync(null, null, expectedPage, expectedPageSize), Times.Once);
  }

  [Fact]
  public async Task GetAdvertisementById_Existente_RetornaComOEnderecoDeRetirada()
  {
    var advertisement = Existing();

    var result = await ControllerWithoutLogin().GetAdvertisementById(advertisement.Id);

    var dto = Assert.IsType<AdvertisementResponseDTO>(Assert.IsType<OkObjectResult>(result.Result).Value);
    Assert.Equal(advertisement.Id, dto.Id);
    Assert.Equal(10, dto.AvailableAmount);
    Assert.Equal("Rua XV, 100 - Centro - Joinville/SC", dto.PickupAddress);
  }

  [Fact]
  public async Task GetAdvertisementById_Inexistente_RetornaNotFound()
  {
    var result = await ControllerWithoutLogin().GetAdvertisementById(Guid.NewGuid());

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  [Fact]
  public async Task GetAdvertisementByUserId_RetornaOsAnunciosDoUsuario()
  {
    _advertisements.Setup(r => r.GetAdvertisementByUserIdAsync(_ownerId)).ReturnsAsync([TestData.Advertisement(_ownerId)]);

    var result = await ControllerWithoutLogin().GetAdvertisementByUserId(_ownerId);

    var ok = Assert.IsType<OkObjectResult>(result.Result);
    Assert.Single(Assert.IsAssignableFrom<IEnumerable<AdvertisementResponseDTO>>(ok.Value));
  }

  // ---------- POST ----------

  [Fact]
  public async Task Create_Valido_SalvaComOUsuarioLogadoComoDono()
  {
    var result = await ControllerLoggedAs(_ownerId).Create(CreateDto());

    var created = Assert.IsType<AdvertisementResponseDTO>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    Assert.Equal(_ownerId, created.UserId);
    Assert.Null(created.PickupAddress); // só entrega: sem endereço
    _advertisements.Verify(r => r.AddAsync(It.Is<Advertisement>(l => l.UserId == _ownerId)), Times.Once);
  }

  [Fact]
  public async Task Create_RetiradaSemEndereco_RetornaBadRequest()
  {
    var dto = CreateDto() with { ReceiveOption = ReceiveOption.Coleta };

    var result = await ControllerLoggedAs(_ownerId).Create(dto);

    Assert.IsType<BadRequestObjectResult>(result.Result);
    _advertisements.Verify(r => r.AddAsync(It.IsAny<Advertisement>()), Times.Never);
  }

  [Fact]
  public async Task Create_SemLogin_RetornaUnauthorized()
  {
    var result = await ControllerWithoutLogin().Create(CreateDto());

    Assert.IsType<UnauthorizedObjectResult>(result.Result);
  }

  // ---------- PUT ----------

  [Fact]
  public async Task Update_PeloDono_AtualizaESalva()
  {
    var advertisement = Existing();

    var result = await ControllerLoggedAs(_ownerId).Update(advertisement.Id, UpdateDto());

    Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal("Andador", advertisement.Title);
    _advertisements.Verify(r => r.UpdateAsync(advertisement), Times.Once);
  }

  [Fact]
  public async Task Update_PorOutroUsuario_RetornaForbidden() // só o dono edita (mesma regra da RN13)
  {
    var advertisement = Existing();

    var result = await ControllerLoggedAs(Guid.NewGuid()).Update(advertisement.Id, UpdateDto());

    Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    _advertisements.Verify(r => r.UpdateAsync(It.IsAny<Advertisement>()), Times.Never);
  }

  [Fact]
  public async Task Update_Inexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_ownerId).Update(Guid.NewGuid(), UpdateDto());

    Assert.IsType<NotFoundObjectResult>(result.Result);
  }

  [Fact]
  public async Task Update_AnuncioEncerrado_RetornaBadRequest()
  {
    var advertisement = Existing();
    advertisement.CloseAdvertisement();

    var result = await ControllerLoggedAs(_ownerId).Update(advertisement.Id, UpdateDto());

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  [Fact]
  public async Task Update_QuantidadeMenorQueOJaEntregue_RetornaBadRequest()
  {
    var advertisement = Existing();
    advertisement.AddDelivered(5);

    var result = await ControllerLoggedAs(_ownerId).Update(advertisement.Id, UpdateDto(quantity: 2));

    Assert.IsType<BadRequestObjectResult>(result.Result);
  }

  // ---------- DELETE (encerrar) ----------

  [Fact]
  public async Task Close_PeloDono_EncerraERetornaNoContent()
  {
    var advertisement = Existing();

    var result = await ControllerLoggedAs(_ownerId).Close(advertisement.Id);

    Assert.IsType<NoContentResult>(result);
    Assert.False(advertisement.IsActive);
  }

  [Fact]
  public async Task Close_PorOutroUsuario_RetornaForbidden()
  {
    var advertisement = Existing();

    var result = await ControllerLoggedAs(Guid.NewGuid()).Close(advertisement.Id);

    Assert.Equal(403, Assert.IsType<ObjectResult>(result).StatusCode);
    Assert.True(advertisement.IsActive);
  }

  [Fact]
  public async Task Close_Inexistente_RetornaNotFound()
  {
    var result = await ControllerLoggedAs(_ownerId).Close(Guid.NewGuid());

    Assert.IsType<NotFoundObjectResult>(result);
  }
}
