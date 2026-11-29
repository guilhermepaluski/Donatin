using Donatin.Domain.Entities;
using Donatin.Domain.Enums;
using Donatin.Infrastructure.Data;
using Donatin.Infrastructure.Repositories;
using Donatin.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Donatin.Tests.Infrastructure.Repositories;

public class ItemRequestRepositoryTests
{
  private readonly string _dbName = Guid.NewGuid().ToString();

  private AppDbContext NewContext() =>
    new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(_dbName).Options);

  // dono do anúncio + quem pede + o anúncio, gravados antes do teste
  private async Task<(User requester, Advertisement advertisement)> SeedAdvertisement()
  {
    var owner = TestData.User();
    var requester = TestData.User();
    TestData.SetPrivate(requester, "Email", "joao@email.com");
    var advertisement = TestData.Advertisement(owner.Id);

    await using var seed = NewContext();
    seed.Users.AddRange(owner, requester);
    seed.Advertisements.Add(advertisement);
    await seed.SaveChangesAsync();
    return (requester, advertisement);
  }

  [Fact]
  public async Task AddWithScheduleAsync_GravaOPedidoEOAgendamentoJuntos()
  {
    var (requester, advertisement) = await SeedAdvertisement();
    var request = new ItemRequest(1, null, ItemRequestMethod.Retirada, null, null, null, null, null, requester.Id, advertisement.Id);

    await using (var context = NewContext())
    {
      await new ItemRequestRepository(context).AddWithScheduleAsync(request, Schedule.ForItemRequest(request.Id, TestData.Future));
    }

    // contexto novo: o Include traz quem pediu, o anúncio com o dono e o agendamento
    await using var check = NewContext();
    var saved = await new ItemRequestRepository(check).GetRequestByIdAsync(request.Id);
    Assert.NotNull(saved!.User);
    Assert.NotNull(saved.Advertisement!.User);
    Assert.Equal(ScheduleStatus.Confirmado, saved.Schedule!.Status);
  }

  [Fact]
  public async Task GetRequestByUserIdEByAdvertisementId_FiltramOsPedidos()
  {
    var (requester, advertisement) = await SeedAdvertisement();
    var request = new ItemRequest(1, null, ItemRequestMethod.Retirada, null, null, null, null, null, requester.Id, advertisement.Id);
    await using (var context = NewContext())
    {
      var repository = new ItemRequestRepository(context);
      await repository.AddWithScheduleAsync(request, Schedule.ForItemRequest(request.Id, TestData.Future));
      request.CancelRequest();
      await repository.SaveChangesAsync();
    }

    await using var check = NewContext();
    var repo = new ItemRequestRepository(check);
    Assert.Equal(ItemRequestStatus.Cancelado, Assert.Single(await repo.GetRequestByUserIdAsync(requester.Id)).Status);
    Assert.Single(await repo.GetRequestByAdvertisementIdAsync(advertisement.Id));
    Assert.Empty(await repo.GetRequestByAdvertisementIdAsync(Guid.NewGuid()));
  }
}
