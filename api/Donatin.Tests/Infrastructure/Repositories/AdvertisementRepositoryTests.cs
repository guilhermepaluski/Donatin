using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Infrastructure.Data;
using Donatin.Infrastructure.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Tests.Infrastructure.Repositories;

// Banco em memória (EF InMemory): testa as consultas do repositório sem PostgreSQL.
public class AdvertisementRepositoryTests
{
  private readonly string _dbName = Guid.NewGuid().ToString();

  private AppDbContext NewContext() =>
    new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(_dbName).Options);

  private async Task Seed(params Advertisement[] advertisements)
  {
    var owner = TestData.User();
    await using var seed = NewContext();
    seed.Users.Add(owner);
    foreach (var advertisement in advertisements)
    {
      TestData.SetPrivate(advertisement, "UserId", owner.Id);
      seed.Advertisements.Add(advertisement);
    }
    await seed.SaveChangesAsync();
  }

  [Fact]
  public async Task SearchAvailablePageAsync_NaoTrazEncerradosNemEsgotados()
  {
    var available = TestData.Advertisement(quantity: 2);
    var closed = TestData.Advertisement();
    closed.CloseAdvertisement();
    var soldOut = TestData.Advertisement(quantity: 1);
    soldOut.AddDelivered(1);
    await Seed(available, closed, soldOut);

    await using var context = NewContext();
    var result = await new AdvertisementRepository(context).SearchAvailablePageAsync(null, null, 1, 30);

    var found = Assert.Single(result.Items);
    Assert.Equal(1, result.TotalCount);
    Assert.Equal(available.Id, found.Id);
    Assert.Equal("Maria", found.User!.Name); // o dono vem junto (Include)
  }

  [Fact]
  public async Task SearchAvailablePageAsync_FiltraPorCategoriaEPalavraChave()
  {
    var chair = TestData.Advertisement(); // categoria Lazer, item "cadeira de rodas"
    var other = new Advertisement("Kit de higiene", "Sabonetes", CampaignCategory.Higiene, "kits", 3, ReceiveOption.Entrega, Guid.NewGuid(), null);
    await Seed(chair, other);

    await using var context = NewContext();
    var repository = new AdvertisementRepository(context);

    Assert.Equal(other.Id, Assert.Single((await repository.SearchAvailablePageAsync(CampaignCategory.Higiene, null, 1, 30)).Items).Id);
    Assert.Equal(chair.Id, Assert.Single((await repository.SearchAvailablePageAsync(null, "RODAS", 1, 30)).Items).Id);
  }

  [Fact]
  public async Task SearchAvailablePageAsync_TrazAPaginaPedidaDosMaisRecentesEOTotal()
  {
    var advertisements = Enumerable.Range(0, 5).Select(_ => TestData.Advertisement()).ToArray();
    for (var i = 0; i < advertisements.Length; i++)
      TestData.SetPrivate(advertisements[i], "CreatedAt", DateTime.UtcNow.AddDays(-i)); // [0] é o mais recente
    await Seed(advertisements);

    await using var context = NewContext();
    var result = await new AdvertisementRepository(context).SearchAvailablePageAsync(null, null, 2, 2);

    Assert.Equal([advertisements[2].Id, advertisements[3].Id], result.Items.Select(a => a.Id));
    Assert.Equal(5, result.TotalCount);
  }

  [Fact]
  public async Task AddAsync_E_UpdateAsync_GravamNoBanco()
  {
    var owner = TestData.User();
    await using (var seed = NewContext())
    {
      seed.Users.Add(owner);
      await seed.SaveChangesAsync();
    }
    var advertisement = TestData.Advertisement(owner.Id);

    await using (var context = NewContext())
    {
      var repository = new AdvertisementRepository(context);
      await repository.AddAsync(advertisement);
      advertisement.CloseAdvertisement();
      await repository.UpdateAsync(advertisement);
    }

    await using var check = NewContext();
    var repo = new AdvertisementRepository(check);
    var saved = await repo.GetAdvertisementByIdAsync(advertisement.Id);
    Assert.False(saved!.IsActive);
    Assert.Equal("Maria", saved.User!.Name);
    Assert.Single(await repo.GetAdvertisementByUserIdAsync(owner.Id));
  }

  [Fact]
  public async Task SearchAvailablePageAsync_MesmaDataDeCriacao_DesempataPeloId()
  {
    var createdAt = DateTime.UtcNow;
    var advertisements = Enumerable.Range(0, 4).Select(_ => TestData.Advertisement()).ToArray();
    foreach (var item in advertisements)
      TestData.SetPrivate(item, "CreatedAt", createdAt);
    await Seed(advertisements);

    await using var context = NewContext();
    var first = await new AdvertisementRepository(context).SearchAvailablePageAsync(null, null, 1, 2);
    var second = await new AdvertisementRepository(context).SearchAvailablePageAsync(null, null, 2, 2);

    Assert.Equal(advertisements.Select(a => a.Id).Order(), first.Items.Concat(second.Items).Select(a => a.Id));
  }
}
