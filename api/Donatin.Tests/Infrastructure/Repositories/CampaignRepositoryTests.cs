using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Infrastructure.Data;
using Donatin.Infrastructure.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Tests.Infrastructure.Repositories;

// Banco em memória (EF InMemory): testa as consultas do repositório sem PostgreSQL.
public class CampaignRepositoryTests
{
  private readonly string _dbName = Guid.NewGuid().ToString(); // um banco novo por teste

  private AppDbContext NewContext() =>
    new(new DbContextOptionsBuilder<AppDbContext>()
      .UseInMemoryDatabase(_dbName)
      .Options);

  [Fact]
  public async Task GetCampaignByUserIdAsync_TrazODonoDaCampanha()
  {
    var owner = TestData.User();
    var campaign = TestData.Campaign(owner.Id);

    await using (var seed = NewContext())
    {
      seed.Users.Add(owner);
      seed.Campaigns.Add(campaign);
      await seed.SaveChangesAsync();
    }

    // contexto novo: sem o Include, o EF não carrega o User sozinho
    await using var context = NewContext();
    var result = await new CampaignRepository(context).GetCampaignByUserIdAsync(owner.Id);

    var found = Assert.Single(result);
    Assert.NotNull(found.User); // nome e cidade do dono aparecem no card da campanha
    Assert.Equal("Maria", found.User!.Name);
  }

  private async Task Seed(params Campaign[] campaigns)
  {
    var owner = TestData.User();
    await using var seed = NewContext();
    seed.Users.Add(owner);
    foreach (var campaign in campaigns)
    {
      TestData.SetPrivate(campaign, "UserId", owner.Id);
      seed.Campaigns.Add(campaign);
    }
    await seed.SaveChangesAsync();
  }

  [Fact]
  public async Task SearchActivePageAsync_TrazAPaginaPedidaDasMaisRecentesEOTotal()
  {
    var campaigns = Enumerable.Range(0, 5).Select(_ => TestData.Campaign()).ToArray();
    for (var i = 0; i < campaigns.Length; i++)
      TestData.SetPrivate(campaigns[i], "CreatedAt", DateTime.UtcNow.AddDays(-i)); // [0] é a mais recente
    var closed = TestData.Campaign();
    closed.CloseCampaign();
    await Seed([.. campaigns, closed]);

    await using var context = NewContext();
    var result = await new CampaignRepository(context).SearchActivePageAsync(null, null, 2, 2);

    Assert.Equal([campaigns[2].Id, campaigns[3].Id], result.Items.Select(c => c.Id));
    Assert.Equal(5, result.TotalCount); // a encerrada não conta
    Assert.Equal("Maria", result.Items[0].User!.Name);
  }

  [Fact]
  public async Task SearchActivePageAsync_NaoTrazCampanhaComAMetaAtingida()
  {
    var open = TestData.Campaign(goal: 10);
    open.AddDonation(9);
    var reached = TestData.Campaign(goal: 10);
    reached.AddDonation(10);
    await Seed(open, reached);

    await using var context = NewContext();
    var result = await new CampaignRepository(context).SearchActivePageAsync(null, null, 1, 30);

    Assert.Equal(open.Id, Assert.Single(result.Items).Id);
    Assert.Equal(1, result.TotalCount);
  }

  [Fact]
  public async Task SearchActivePageAsync_FiltraPorCategoriaEPalavraChave()
  {
    var coats = TestData.Campaign(); // categoria Roupas, título "Agasalhos para o inverno"
    var food = new Campaign("Ração para o abrigo", "Arrecadação de ração", CampaignCategory.Animais, "ração", 10, ReceiveOption.Coleta, Guid.NewGuid(), null, TestData.Future,
      "89201000", "Rua XV", "Centro", "100", null, "Joinville", "SC");
    await Seed(coats, food);

    await using var context = NewContext();
    var repository = new CampaignRepository(context);

    var byCategory = await repository.SearchActivePageAsync(CampaignCategory.Animais, null, 1, 30);
    Assert.Equal(food.Id, Assert.Single(byCategory.Items).Id);
    Assert.Equal(1, byCategory.TotalCount);
    Assert.Equal(coats.Id, Assert.Single((await repository.SearchActivePageAsync(null, "INVERNO", 1, 30)).Items).Id);
  }

  [Fact]
  public async Task SearchActivePageAsync_MesmaDataDeCriacao_DesempataPeloId()
  {
    var createdAt = DateTime.UtcNow;
    var campaigns = Enumerable.Range(0, 4).Select(_ => TestData.Campaign()).ToArray();
    foreach (var item in campaigns)
      TestData.SetPrivate(item, "CreatedAt", createdAt);
    await Seed(campaigns);

    await using var context = NewContext();
    var first = await new CampaignRepository(context).SearchActivePageAsync(null, null, 1, 2);
    var second = await new CampaignRepository(context).SearchActivePageAsync(null, null, 2, 2);

    Assert.Equal(campaigns.Select(c => c.Id).Order(), first.Items.Concat(second.Items).Select(c => c.Id));
  }
}
