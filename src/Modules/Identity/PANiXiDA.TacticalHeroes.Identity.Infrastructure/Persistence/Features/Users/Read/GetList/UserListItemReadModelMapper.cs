using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.GetList;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class UserListItemReadModelMapper
    : IReadModelMapper<Guid, UserReadDbModel, UserListItemReadModel>
{
    public static partial IQueryable<UserListItemReadModel> ProjectTo(
        IQueryable<UserReadDbModel> query);

    [MapProperty(
        nameof(UserReadDbModel.UserName),
        nameof(UserListItemReadModel.UserName),
        SuppressNullMismatchDiagnostic = true)]
    [MapProperty(
        nameof(UserReadDbModel.EmailConfirmed),
        nameof(UserListItemReadModel.IsConfirmed))]
    [MapProperty(
        nameof(UserReadDbModel.Status),
        nameof(UserListItemReadModel.StatusDisplayName),
        Use = nameof(ToStatusDisplayName))]
    private static partial UserListItemReadModel ToReadModel(UserReadDbModel user);

    [UserMapping(Default = false)]
    private static string ToStatusDisplayName(Application.Enumerations.UserStatus status) =>
        UserStatus.FromName(name: status.ToString()).DisplayName;
}
