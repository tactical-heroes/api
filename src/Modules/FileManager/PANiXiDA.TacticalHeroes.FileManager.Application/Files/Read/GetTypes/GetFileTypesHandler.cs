using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

public sealed class GetFileTypesHandler
    : IQueryHandler<GetFileTypesQuery, Result<IReadOnlyList<FileTypeReadModel>>>, IRequireAuthorization
{
    public Task<Result<IReadOnlyList<FileTypeReadModel>>> HandleAsync(
        GetFileTypesQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<FileTypeReadModel> types = [.. FileType.GetAll()
            .OrderBy(type => type.Id)
            .Select(type => new FileTypeReadModel(
                Code: type.Name,
                DisplayName: type.DisplayName,
                OwnerRequired: type.RequiresOwner))];

        return Task.FromResult(Result.Success(types));
    }
}
