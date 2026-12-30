using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

using PANiXiDA.TacticalHeroes.Identity.Domain.Roles;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Roles.Write.DbModels;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Write.DbModels;

#pragma warning disable IDE0130 // Match the namespace of the packaged partial class.
namespace PANiXiDA.Core.ArchitectureTests.Generated;
#pragma warning restore IDE0130

public sealed partial class EntityFrameworkChecks
{
    static partial void Configure(EntityFrameworkOptions options)
    {
        InfrastructureCheckConfiguration.Configure(options);
        options.RequireDefaultSorting = true;
        options.AlternateInlineEntityName = static aggregate => aggregate switch
        {
            _ when aggregate == typeof(User) => nameof(ApplicationUser),
            _ when aggregate == typeof(Role) => nameof(ApplicationRole),
            _ => null
        };
    }
}
