namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

public sealed record WithActions<T>(T Data, IReadOnlyList<FileManagerAction> Actions)
    where T : IReadModel
{
    public static PaginationResult<WithActions<T>> FromPage(
        PaginationResult<T> page,
        Func<T, IReadOnlyList<FileManagerAction>> getActions)
    {
        return PaginationResult<WithActions<T>>.Create(
            items: page.Items.Select(item => new WithActions<T>(item, getActions(item))),
            pageNumber: page.PageNumber,
            pageSize: page.PageSize,
            totalCount: page.TotalCount);
    }
}
