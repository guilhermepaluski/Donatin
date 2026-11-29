using Donatin.Api.Controllers;
using Donatin.Api.DTOs.UserDTOs;
using Donatin.Domain.Entities;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Donatin.Tests.Controllers;

public class InstitutionsControllerTests
{
  private readonly Mock<IUserRepository> _users = new();
  private readonly Mock<ICampaignRepository> _campaigns = new();

  private InstitutionsController Controller() => new(_users.Object, _campaigns.Object);

  // instituição (com CNPJ) com o nome que o teste precisa
  private static User Institution(string name)
  {
    var user = TestData.User("12345678000199");
    TestData.SetPrivate(user, "Name", name);
    return user;
  }

  private void Returns(IEnumerable<User> institutions, IEnumerable<Campaign>? activeCampaigns = null)
  {
    _users.Setup(r => r.GetInstitutionsAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(institutions);
    _campaigns.Setup(r => r.SearchActiveAsync(null, null)).ReturnsAsync(activeCampaigns ?? []);
  }

  private static List<InstitutionDTO> Body(IActionResult result) =>
    Assert.IsAssignableFrom<IEnumerable<InstitutionDTO>>(Assert.IsType<OkObjectResult>(result).Value).ToList();

  // ---------- GET /institutions (RF13) ----------

  [Fact]
  public async Task GetAll_RetornaAsInstituicoesComOPerfilPublicoEOEndereco()
  {
    var abrigo = Institution("Abrigo Esperança");
    Returns([abrigo]);

    var body = Body(await Controller().GetAllAsync(null));

    var item = Assert.Single(body);
    Assert.Equal(abrigo.Id, item.Profile.Id);
    Assert.True(item.Profile.IsInstitution);
    Assert.Equal("Rua A, 10 - Centro - Joinville/SC", item.Profile.Address); // usado no "Ver no mapa"
    Assert.Equal("47999999999", item.Profile.Phone);
  }

  [Fact]
  public async Task GetAll_ContaAsCampanhasAtivasDeCadaInstituicao()
  {
    var abrigo = Institution("Abrigo Esperança");
    var creche = Institution("Creche Alegria");
    Returns([abrigo, creche], [TestData.Campaign(abrigo.Id), TestData.Campaign(abrigo.Id), TestData.Campaign(Guid.NewGuid())]);

    var body = Body(await Controller().GetAllAsync(null));

    Assert.Equal(2, body.Single(i => i.Profile.Id == abrigo.Id).ActiveCampaigns);
    Assert.Equal(0, body.Single(i => i.Profile.Id == creche.Id).ActiveCampaigns);
  }

  [Fact]
  public async Task GetAll_MostraPrimeiroQuemTemCampanhasAtivasEDepoisPorNome()
  {
    var semCampanha = Institution("Asilo Bem Viver");
    var umaCampanha = Institution("Creche Alegria");
    var duasCampanhas = Institution("Projeto Sorriso");
    var outraSemCampanha = Institution("Abrigo Esperança");
    Returns([semCampanha, umaCampanha, duasCampanhas, outraSemCampanha],
      [TestData.Campaign(umaCampanha.Id), TestData.Campaign(duasCampanhas.Id), TestData.Campaign(duasCampanhas.Id)]);

    var body = Body(await Controller().GetAllAsync(null));

    Assert.Equal(["Projeto Sorriso", "Creche Alegria", "Abrigo Esperança", "Asilo Bem Viver"], body.Select(i => i.Profile.Name));
  }

  [Fact]
  public async Task GetAll_RepassaAPalavraChaveSemEspacosParaORepositorio()
  {
    Returns([]);

    await Controller().GetAllAsync("  centro  ");

    _users.Verify(r => r.GetInstitutionsAsync("centro", It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task GetAll_PalavraChaveVazia_BuscaTodas()
  {
    Returns([]);

    await Controller().GetAllAsync("   ");

    _users.Verify(r => r.GetInstitutionsAsync(null, It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task GetAll_SemInstituicoes_RetornaListaVazia()
  {
    Returns([]);

    Assert.Empty(Body(await Controller().GetAllAsync(null)));
  }
}
