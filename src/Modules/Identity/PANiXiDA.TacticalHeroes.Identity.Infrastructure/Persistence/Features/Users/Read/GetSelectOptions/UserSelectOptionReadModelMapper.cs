using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.GetSelectOptions;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class UserSelectOptionReadModelMapper
    : IReadModelMapper<Guid, UserReadDbModel, UserSelectOptionReadModel>
{
    public static partial IQueryable<UserSelectOptionReadModel> ProjectTo(
        IQueryable<UserReadDbModel> query);

    [MapProperty(nameof(UserReadDbModel.UserName), nameof(UserSelectOptionReadModel.Name))]
    private static partial UserSelectOptionReadModel ToReadModel(UserReadDbModel user);
}
