using Donatin.Domain.Entities;

namespace Donatin.Api.DTOs.UserDTOs;

// RF13: item da lista de instituições = o mesmo perfil público + quantas campanhas ativas ela tem
public class InstitutionDTO
{
  public PublicUserDTO Profile { get; private set; } = null!;
  public int ActiveCampaigns { get; private set; }

  public static InstitutionDTO FromEntity(User user, int activeCampaigns) => new()
  {
    Profile = PublicUserDTO.FromEntity(user),
    ActiveCampaigns = activeCampaigns
  };
}
