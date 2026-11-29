using Donatin.Api.Controllers;
using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Domain.Interfaces.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Donatin.Tests.Controllers;

// RF27: o impacto usa a métrica do RFC = soma das quantidades das doações CONCLUÍDAS
public class ImpactControllerTests
{
  private readonly Mock<IDonationRepository> _donations = new();
  private readonly Mock<ICampaignRepository> _campaigns = new();
  private readonly Mock<IUserRepository> _users = new();

  private readonly Guid _userId = Guid.NewGuid();

  private ImpactController Controller(string? claimValue = null)
  {
    var controller = new ImpactController(_donations.Object, _campaigns.Object, _users.Object);
    TestData.LoginWithClaim(controller, claimValue);
    return controller;
  }

  private static Campaign CampaignOf(CampaignCategory category)
  {
    var campaign = TestData.Campaign();
    TestData.SetPrivate(campaign, "Category", category);
    return campaign;
  }

  private static Donation Completed(Campaign campaign, decimal quantity)
  {
    var donation = TestData.Donation(campaign, quantity: quantity);
    donation.ConfirmDonation();
    return donation;
  }

  // o controller devolve um objeto anônimo; o teste lê o campo pelo nome, como o JSON que o front recebe
  private static object? Field(object source, string name) =>
    source.GetType().GetProperty(name)!.GetValue(source);

  private static object Body(IActionResult result) =>
    Assert.IsType<OkObjectResult>(result).Value!;

  // o usuário logado doou isto e as campanhas dele têm aquilo
  private async Task<object> MineWith(IEnumerable<Donation> myDonations, IEnumerable<Campaign>? myCampaigns = null)
  {
    _donations.Setup(r => r.GetDonationByUserIdAsync(_userId)).ReturnsAsync(myDonations);
    _campaigns.Setup(r => r.GetCampaignByUserIdAsync(_userId)).ReturnsAsync(myCampaigns ?? []);

    return Body(await Controller(_userId.ToString()).GetMineAsync());
  }

  // ---------- GET /impact/mine (RF27) ----------

  [Fact]
  public async Task Mine_SoContaAsDoacoesConcluidas()
  {
    var campaign = TestData.Campaign();
    var pending = TestData.Donation(campaign, quantity: 10);
    var cancelled = TestData.Donation(campaign, quantity: 20);
    cancelled.CancelDonation();

    var body = await MineWith([Completed(campaign, 3), Completed(campaign, 2), pending, cancelled]);

    Assert.Equal(5m, Field(body, "itemsDonated"));
    Assert.Equal(2, Field(body, "completedDonations"));
  }

  [Fact]
  public async Task Mine_ContaQuantasCampanhasDiferentesForamAjudadas()
  {
    var agasalhos = TestData.Campaign();
    var brinquedos = TestData.Campaign();

    var body = await MineWith([Completed(agasalhos, 1), Completed(agasalhos, 1), Completed(brinquedos, 1)]);

    Assert.Equal(2, Field(body, "campaignsHelped"));
  }

  [Fact]
  public async Task Mine_AgrupaOsItensPorCategoria_DoMaiorParaOMenor()
  {
    var roupas = CampaignOf(CampaignCategory.Roupas);
    var higiene = CampaignOf(CampaignCategory.Higiene);

    var body = await MineWith([Completed(roupas, 2), Completed(higiene, 5), Completed(roupas, 1)]);

    var categories = Assert.IsAssignableFrom<IEnumerable<object>>(Field(body, "byCategory")).ToList();
    Assert.Equal([CampaignCategory.Higiene, CampaignCategory.Roupas], categories.Select(c => Field(c, "category")));
    Assert.Equal([5m, 3m], categories.Select(c => Field(c, "items")));
  }

  [Fact]
  public async Task Mine_ItensRecebidosSaoOArrecadadoDasMinhasCampanhas()
  {
    var mine1 = TestData.Campaign(_userId);
    mine1.AddDonation(4); // CurrentAmount só sobe quando o dono confirma o recebimento
    var mine2 = TestData.Campaign(_userId);
    mine2.AddDonation(6);

    var body = await MineWith([], [mine1, mine2]);

    Assert.Equal(10m, Field(body, "itemsReceived"));
  }

  [Fact]
  public async Task Mine_SemDoacoesConcluidas_TudoZero()
  {
    var body = await MineWith([TestData.Donation(TestData.Campaign())]);

    Assert.Equal(0m, Field(body, "itemsDonated"));
    Assert.Equal(0, Field(body, "completedDonations"));
    Assert.Equal(0, Field(body, "campaignsHelped"));
    Assert.Empty(Assert.IsAssignableFrom<IEnumerable<object>>(Field(body, "byCategory")));
    Assert.Equal(0m, Field(body, "itemsReceived"));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("nao-eh-um-guid")]
  public async Task Mine_SemUsuarioValidoNoToken_RetornaUnauthorized(string? claimValue)
  {
    var result = await Controller(claimValue).GetMineAsync();

    Assert.IsType<UnauthorizedObjectResult>(result);
  }

  // ---------- GET /impact (Home) ----------

  [Fact]
  public async Task Platform_SomaOsItensDoadosEContaInstituicoesECampanhasAtivas()
  {
    var campaign = TestData.Campaign();
    _donations.Setup(r => r.GetDonationByStatusAsync(DonationStatus.Concluida))
      .ReturnsAsync([Completed(campaign, 3), Completed(campaign, 7)]);
    _users.Setup(r => r.GetInstitutionsAsync(null, It.IsAny<CancellationToken>()))
      .ReturnsAsync([TestData.User("12345678000199"), TestData.User("98765432000199")]);
    _campaigns.Setup(r => r.SearchActiveAsync(null, null))
      .ReturnsAsync([TestData.Campaign(), TestData.Campaign(), TestData.Campaign()]);

    var body = Body(await Controller().GetPlatformAsync());

    Assert.Equal(10m, Field(body, "itemsDonated"));
    Assert.Equal(2, Field(body, "completedDonations"));
    Assert.Equal(2, Field(body, "institutions"));
    Assert.Equal(3, Field(body, "activeCampaigns"));
  }
}
