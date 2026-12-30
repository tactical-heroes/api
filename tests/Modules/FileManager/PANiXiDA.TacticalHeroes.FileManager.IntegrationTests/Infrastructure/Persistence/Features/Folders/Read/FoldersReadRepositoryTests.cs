using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

using AppFileType = PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileType;
using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.IntegrationTests.Infrastructure.Persistence.Features.Folders.Read;

public sealed class FoldersReadRepositoryTests(IntegrationTestFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact(DisplayName = "GetSelectOptionsAsync should limit matching folders when owner and type are supplied")]
    public async Task GetSelectOptionsAsync_Should_LimitMatchingFolders_When_OwnerAndTypeAreSupplied()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        await AddFolderAsync("Archive", "Personal", owner);
        await AddFolderAsync("Atlas", "Personal", Guid.NewGuid());
        await AddFolderAsync("Atlas", "Avatar", null);
        await AddFolderAsync("Atlas", "Personal", owner, deleted: true);
        await AddFolderAsync("Zulu atlas", "Personal", owner);
        var first = await AddFolderAsync("North atlas", "Personal", owner);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var options = await repository.GetSelectOptionsAsync(
            new FoldersFilter(" ATL ", AppFileType.Personal, owner),
            new LimitParameters(1),
            cancellationToken);

        var option = options.ShouldHaveSingleItem();
        option.Id.ShouldBe(first.Id.Value);
        option.Name.ShouldBe("North atlas");
    }

    [Fact(DisplayName = "Folder read repository should find persisted identifiers when folder exists")]
    public async Task ExistsByIdAsync_Should_MatchPersistedIdentifiers_When_FolderExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var scope = Fixture.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();
        var folder = Folder.Create(
            name: FolderName.Create("Avatars").Value,
            allowedFileType: FileType.Avatar,
            userId: null)
            .Value;
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersRepository>();
        repository.Add(folder);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
            .SaveChangesAsync(cancellationToken);

        var exists = await readRepository.ExistsByIdAsync(folder.Id.Value, cancellationToken);
        var missing = await readRepository.ExistsByIdAsync(Guid.CreateVersion7(), cancellationToken);

        exists.ShouldBeTrue();
        missing.ShouldBeFalse();
    }

    [Fact(DisplayName = "Folder read repository should reflect persisted rows when folder is added")]
    public async Task AnyAsync_Should_ReflectPersistedRows_When_FolderIsAdded()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var scope = Fixture.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersRepository>();
        var folder = Folder.Create(
            name: FolderName.Create("Avatars").Value,
            allowedFileType: FileType.Avatar,
            userId: null)
            .Value;

        var before = await readRepository.AnyAsync(cancellationToken);
        repository.Add(folder);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
            .SaveChangesAsync(cancellationToken);
        var after = await readRepository.AnyAsync(cancellationToken);

        before.ShouldBeFalse();
        after.ShouldBeTrue();
    }

    [Theory(
        DisplayName = "Folder read model should restore all columns without tracking when parent and ownership vary")]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ReadDbModel_Should_RestoreAllColumnsWithoutTracking_When_ParentAndOwnershipVary(
        bool nested,
        bool personal)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        UserId? userId = personal ? UserId.Create(Guid.CreateVersion7()).Value : null;
        var folder = Folder.Create(
            name: FolderName.Create("Avatars").Value,
            allowedFileType: personal ? FileType.Personal : FileType.Avatar,
            userId: userId)
            .Value;
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersRepository>();
        repository.Add(folder);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
            .SaveChangesAsync(cancellationToken);
        if (nested)
        {
            folder = folder.CreateChild(FolderName.Create("Players").Value);
            repository.Add(folder);
            await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                .SaveChangesAsync(cancellationToken);
        }

        var writeContext = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        var persisted = (await writeContext.Entry(folder).GetDatabaseValuesAsync(cancellationToken))!;
        var readContext = scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>();

        var model = await readContext.Set<FolderReadDbModel>()
            .SingleAsync(row => row.Id == folder.Id.Value, cancellationToken);

        model.Id.ShouldBe(folder.Id.Value);
        model.Name.ShouldBe(folder.Name.Value);
        model.AllowedFileType.ToString().ShouldBe(folder.AllowedFileType.Name);
        model.UserId.ShouldBe(userId?.Value);
        model.ParentId.ShouldBe(folder.ParentId?.Value);
        model.CreatedAt.ShouldBe(persisted.GetValue<DateTime>("CreatedAt"));
        model.UpdatedAt.ShouldBe(persisted.GetValue<DateTime>("UpdatedAt"));
        model.DeletedAt.ShouldBeNull();
        readContext.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Theory(
        DisplayName = "Folder read model should load parent and direct children without tracking when depth varies")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ReadDbModel_Should_LoadParentAndDirectChildrenWithoutTracking_When_DepthVaries(int depth)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var root = Folder.Create(
            name: FolderName.Create("Avatars").Value,
            allowedFileType: FileType.Avatar,
            userId: null)
            .Value;
        var child = root.CreateChild(FolderName.Create("Players").Value);
        var grandchild = child.CreateChild(FolderName.Create("Heroes").Value);
        Folder[] folders = [root, child, grandchild];
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersRepository>();
        foreach (var folder in folders)
        {
            repository.Add(folder);
            await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                .SaveChangesAsync(cancellationToken);
        }

        var readContext = scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>();
        var id = folders[depth].Id.Value;

        var model = await readContext.Set<FolderReadDbModel>()
            .Include(folder => folder.Parent)
            .Include(folder => folder.Children)
            .SingleAsync(folder => folder.Id == id, cancellationToken);

        (model.Parent?.Id).ShouldBe(folders[depth].ParentId?.Value);
        model.Children.Select(folder => folder.Id).ShouldBe(
            folders.Where(folder => folder.ParentId == folders[depth].Id)
                .Select(folder => folder.Id.Value));
        readContext.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Theory(DisplayName = "Folder repository should filter before paging when type and owner vary")]
    [InlineData(AppFileType.Personal, true, 2, "Gamma")]
    [InlineData(AppFileType.Personal, false, 4, "Beta")]
    [InlineData(AppFileType.Avatar, false, 1, "Avatar")]
    [InlineData(null, true, 3, "Avatar")]
    [InlineData(null, false, 5, "Avatar")]
    public async Task GetPageAsync_Should_FilterBeforePaging_When_TypeAndOwnerVary(
        AppFileType? type,
        bool own,
        long total,
        string name)
    {
        var userId = Guid.NewGuid();
        await AddFolderAsync("Alpha", "Personal", userId);
        await AddFolderAsync("Gamma", "Personal", userId);
        await AddFolderAsync("Beta", "Personal", Guid.NewGuid());
        await AddFolderAsync("Delta", "Personal", Guid.NewGuid());
        await AddFolderAsync("Avatar", "Avatar", null);
        await AddFolderAsync("Aardvark", "Personal", userId, deleted: true);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var page = await repository.GetPageAsync(
            new FoldersFilter(AllowedFileType: type, UserId: own ? userId : null),
            new PaginationParameters(type == AppFileType.Avatar ? 1 : 2, 1),
            SortingParameters.None,
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(total);
        page.Items.ShouldHaveSingleItem().Name.ShouldBe(name);
        scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>().ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Folder repository should search inside the selection when search has whitespace")]
    public async Task GetPageAsync_Should_SearchInsideSelection_When_SearchHasWhitespace()
    {
        var userId = Guid.NewGuid();
        var folder = await AddFolderAsync("Annual REPORT", "Personal", userId);
        await AddFolderAsync("Foreign report", "Personal", Guid.NewGuid());
        await AddFolderAsync("Avatar report", "Avatar", null);
        await AddFolderAsync("Deleted report", "Personal", userId, deleted: true);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var page = await repository.GetPageAsync(
            new FoldersFilter(Search: " RePoRt ", AllowedFileType: AppFileType.Personal, UserId: userId),
            new PaginationParameters(),
            SortingParameters.None,
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(1);
        page.Items.ShouldHaveSingleItem().Id.ShouldBe(folder.Id.Value);
    }

    [Theory(DisplayName = "Folder repository should project parent metadata when parent visibility varies")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetPageAsync_Should_ProjectParentMetadata_When_ParentVisibilityVaries(bool parentDeleted)
    {
        var parent = await AddFolderAsync("Parent", "Avatar", null);
        var child = parent.CreateChild(FolderName.Create("Child").Value);
        await using var scope = Fixture.CreateScope();
        scope.ServiceProvider.GetRequiredService<IFoldersRepository>().Add(child);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
            .SaveChangesAsync(TestContext.Current.CancellationToken);
        if (parentDeleted)
        {
            await using var deletionScope = Fixture.CreateScope();
            var writeRepository = deletionScope.ServiceProvider.GetRequiredService<IFoldersRepository>();
            var stored = await writeRepository.GetByIdAsync(parent.Id, TestContext.Current.CancellationToken);
            writeRepository.Delete(stored!);
            await deletionScope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                .SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var page = await repository.GetPageAsync(
            new FoldersFilter(AllowedFileType: AppFileType.Avatar),
            new PaginationParameters(),
            SortingParameters.None,
            TestContext.Current.CancellationToken);

        var item = page.Items.Single(folder => folder.Id == child.Id.Value);
        item.Name.ShouldBe(child.Name.Value);
        item.AllowedFileType.ShouldBe(AppFileType.Avatar);
        item.AllowedFileTypeDisplayName.ShouldBe(child.AllowedFileType.DisplayName);
        item.ParentId.ShouldBe(parent.Id.Value);
        item.ParentName.ShouldBe(parentDeleted ? null : parent.Name.Value);
        page.TotalCount.ShouldBe(parentDeleted ? 1 : 2);
        if (!parentDeleted)
        {
            var root = page.Items.Single(folder => folder.Id == parent.Id.Value);
            root.ParentId.ShouldBeNull();
            root.ParentName.ShouldBeNull();
        }
        scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>().ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Folder repository should break ties by descending id when names are equal")]
    public async Task GetPageAsync_Should_BreakTiesByDescendingId_When_NamesAreEqual()
    {
        var first = await AddFolderAsync("Same", "Avatar", null);
        var second = await AddFolderAsync("Same", "Avatar", null);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();
        var filter = new FoldersFilter(AllowedFileType: AppFileType.Avatar);

        var firstPage = await repository.GetPageAsync(
            filter,
            new PaginationParameters(1, 1),
            SortingParameters.None,
            TestContext.Current.CancellationToken);
        var secondPage = await repository.GetPageAsync(
            filter,
            new PaginationParameters(2, 1),
            SortingParameters.None,
            TestContext.Current.CancellationToken);

        var ids = new[] { first.Id.Value, second.Id.Value }.OrderDescending().ToArray();
        firstPage.Items.ShouldHaveSingleItem().Id.ShouldBe(ids[0]);
        secondPage.Items.ShouldHaveSingleItem().Id.ShouldBe(ids[1]);
    }

    [Theory(DisplayName = "Folder repository should preserve total when the requested page has no items")]
    [InlineData(0)]
    [InlineData(1)]
    public async Task GetPageAsync_Should_PreserveTotal_When_TheRequestedPageHasNoItems(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await AddFolderAsync("Folder", "Avatar", null);
        }
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var page = await repository.GetPageAsync(
            new FoldersFilter(AllowedFileType: AppFileType.Avatar),
            new PaginationParameters(2, 1),
            SortingParameters.None,
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(count);
        page.Items.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Folder details should project persisted metadata when type and parent state vary")]
    [InlineData("Personal", "root")]
    [InlineData("Personal", "nested")]
    [InlineData("Personal", "deleted-parent")]
    [InlineData("Avatar", "root")]
    [InlineData("Avatar", "nested")]
    [InlineData("Avatar", "deleted-parent")]
    public async Task GetDetailsByIdAsync_Should_ProjectPersistedMetadata_When_TypeAndParentStateVary(
        string type,
        string parentState)
    {
        var userId = type == "Personal" ? Guid.NewGuid() : (Guid?)null;
        var parent = await AddFolderAsync("Parent", type, userId);
        var folder = parent;
        if (parentState != "root")
        {
            folder = parent.CreateChild(FolderName.Create("Child").Value);
            await using (var writeScope = Fixture.CreateScope())
            {
                writeScope.ServiceProvider.GetRequiredService<IFoldersRepository>().Add(folder);
                await writeScope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                    .SaveChangesAsync(TestContext.Current.CancellationToken);
            }
            if (parentState == "deleted-parent")
            {
                await using var deletionScope = Fixture.CreateScope();
                var writeRepository = deletionScope.ServiceProvider.GetRequiredService<IFoldersRepository>();
                var stored = await writeRepository.GetByIdAsync(parent.Id, TestContext.Current.CancellationToken);
                writeRepository.Delete(stored!);
                await deletionScope.ServiceProvider
                    .GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                    .SaveChangesAsync(TestContext.Current.CancellationToken);
            }
        }
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var details = await repository.GetDetailsByIdAsync(folder.Id.Value, TestContext.Current.CancellationToken);

        details.ShouldNotBeNull();
        details.Id.ShouldBe(folder.Id.Value);
        details.Name.ShouldBe(folder.Name.Value);
        details.AllowedFileType.ToString().ShouldBe(type);
        details.AllowedFileTypeDisplayName.ShouldBe(folder.AllowedFileType.DisplayName);
        details.UserId.ShouldBe(userId);
        details.ParentId.ShouldBe(parentState == "root" ? null : parent.Id.Value);
        details.ParentName.ShouldBe(parentState == "nested" ? "Parent" : null);
        scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>().ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Theory(DisplayName = "Folder details should be absent when folder is unknown or deleted")]
    [InlineData("Personal", false)]
    [InlineData("Personal", true)]
    [InlineData("Avatar", false)]
    [InlineData("Avatar", true)]
    public async Task GetDetailsByIdAsync_Should_BeAbsent_When_FolderIsUnknownOrDeleted(string type, bool deleted)
    {
        var folder = await AddFolderAsync("Folder", type, type == "Personal" ? Guid.NewGuid() : null, deleted);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var details = await repository.GetDetailsByIdAsync(
            deleted ? folder.Id.Value : Guid.NewGuid(),
            TestContext.Current.CancellationToken);

        details.ShouldBeNull();
    }

    [Theory(
        DisplayName = "Folder reconciliation should return all matches when old deleted parents have active contents")]
    [InlineData("Personal")]
    [InlineData("Avatar")]
    public async Task GetDeletedIdsWithActiveContentsAsync_Should_ReturnAll_When_OldDeletedParentsHaveActiveContents(
        string type)
    {
        var ct = TestContext.Current.CancellationToken;
        var owner = type == "Personal" ? UserId.Create(Guid.NewGuid()).Value : (UserId?)null;
        var parents = Enumerable.Range(0, 109)
            .Select(index => Folder.Create(
                FolderName.Create($"Parent {index}").Value,
                FileType.FromName(type),
                owner)
                .Value)
            .ToArray();
        var deletedChild = parents[108].CreateChild(FolderName.Create("Deleted child").Value);
        var deletedFile = File.Create(FileName.Create("deleted.txt").Value, FileType.FromName(type), owner).Value;
        deletedFile.MoveTo(parents[108]);
        await using (var scope = Fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.AddRange(parents);
            for (var index = 0; index < 105; index++)
            {
                if (index % 3 == 0)
                {
                    db.Add(parents[index].CreateChild(FolderName.Create("Child").Value));
                }
                else
                {
                    var file = File.Create(
                        FileName.Create($"file-{index}.txt").Value,
                        FileType.FromName(type),
                        owner)
                        .Value;
                    file.MoveTo(parents[index]);
                    if (index % 3 == 2)
                    {
                        file.CompleteUpload(
                            FileContentType.Create("text/plain").Value,
                            FileSize.Create(1).Value,
                            FileVersionId.Create("initial").Value);
                    }
                    db.Add(file);
                }
            }
            var mixedFile = File.Create(
                FileName.Create("also-active.txt").Value,
                FileType.FromName(type),
                owner)
                .Value;
            mixedFile.MoveTo(parents[0]);
            db.Add(mixedFile);
            db.Add(parents[105].CreateChild(FolderName.Create("Active parent child").Value));
            var deletingFile = File.Create(
                FileName.Create("deleting.txt").Value,
                FileType.FromName(type),
                owner)
                .Value;
            deletingFile.MoveTo(parents[107]);
            deletingFile.BeginDeletion();
            db.AddRange(deletingFile, deletedChild, deletedFile);
            await db.SaveChangesAsync(ct);
            var deletedIds = parents.Where((_, index) => index != 105)
                .Select(folder => folder.Id.Value)
                .Append(deletedChild.Id.Value)
                .ToArray();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE file_manager.folders SET deleted_at = {DateTime.UnixEpoch} WHERE id = ANY({deletedIds})",
                ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE file_manager.files SET deleted_at = {DateTime.UnixEpoch} WHERE id = {deletedFile.Id.Value}",
                ct);
        }
        await using var queryScope = Fixture.CreateScope();
        var repository = queryScope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();
        var loaded = await repository.GetDeletedIdsWithActiveContentsAsync(ct);

        var expectedIds = parents.Take(105).Select(folder => folder.Id.Value).Order();
        loaded.Order().ShouldBe(expectedIds);
        var context = queryScope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>();
        context.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Theory(DisplayName = "Breadcrumbs should run from root to current folder when depth varies")]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(105)]
    public async Task GetBreadcrumbsAsync_Should_RunFromRootToCurrentFolder_When_DepthVaries(int depth)
    {
        var ct = TestContext.Current.CancellationToken;
        List<Folder> path = [CreateFolder()];
        for (var index = 0; index < depth; index++)
        {
            path.Add(path[^1].CreateChild(FolderName.Create($"Level {index}").Value));
        }

        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(path);
        db.Add(path[0].CreateChild(FolderName.Create("Sibling").Value));
        await db.SaveChangesAsync(ct);
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var breadcrumbs = await repository.GetBreadcrumbsAsync(path[^1].Id.Value, ct);

        breadcrumbs.Select(item => item.Id).ShouldBe(path.Select(folder => folder.Id.Value));
        breadcrumbs.Select(item => item.Name).ShouldBe(path.Select(folder => folder.Name.Value));
        breadcrumbs.Select(item => item.Depth).ShouldBe(Enumerable.Range(0, depth + 1).Reverse());
        scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>().ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Theory(DisplayName = "Ancestor check should match ancestry when depth and deletion vary")]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(105, false)]
    [InlineData(5, true)]
    public async Task HasAncestorAsync_Should_MatchAncestry_When_DepthAndDeletionVary(int depth, bool deleted)
    {
        var ct = TestContext.Current.CancellationToken;
        var root = CreateFolder();
        var sibling = root.CreateChild(FolderName.Create("Sibling").Value);
        var otherRoot = CreateFolder();
        List<Folder> chain = [root];
        for (var index = 0; index < depth; index++)
        {
            chain.Add(chain[^1].CreateChild(FolderName.Create($"Level {index}").Value));
        }
        await using (var scope = Fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.AddRange(chain);
            db.AddRange(sibling, otherRoot);
            await db.SaveChangesAsync(ct);
        }
        if (deleted)
        {
            await using var scope = Fixture.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            var deletedFolder = await db.Set<Folder>().SingleAsync(folder => folder.Id == chain[1].Id, ct);
            db.Remove(deletedFolder);
            await db.SaveChangesAsync(ct);
        }
        await using var readScope = Fixture.CreateScope();
        var repository = readScope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        List<bool> matches = [];
        foreach (var ancestor in chain.Take(depth))
        {
            matches.Add(await repository.HasAncestorAsync(chain[^1].Id.Value, ancestor.Id.Value, ct));
        }
        var self = await repository.HasAncestorAsync(chain[^1].Id.Value, chain[^1].Id.Value, ct);
        var siblingMatch = await repository.HasAncestorAsync(chain[^1].Id.Value, sibling.Id.Value, ct);
        var otherRootMatch = await repository.HasAncestorAsync(chain[^1].Id.Value, otherRoot.Id.Value, ct);

        matches.ShouldAllBe(match => match);
        self.ShouldBeFalse();
        siblingMatch.ShouldBeFalse();
        otherRootMatch.ShouldBeFalse();
        readScope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>()
            .ChangeTracker
            .Entries()
            .ShouldBeEmpty();
    }

    [Fact(DisplayName = "Ancestor check should return false when folder is missing")]
    public async Task HasAncestorAsync_Should_ReturnFalse_When_FolderIsMissing()
    {
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var exists = await repository.HasAncestorAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            TestContext.Current.CancellationToken);

        exists.ShouldBeFalse();
    }

    [Fact(DisplayName = "Ancestor check should terminate when existing rows contain a cycle")]
    public async Task HasAncestorAsync_Should_Terminate_When_ExistingRowsContainACycle()
    {
        var ct = TestContext.Current.CancellationToken;
        var first = CreateFolder();
        var second = CreateFolder();
        await using (var scope = Fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.AddRange(first, second);
            await db.SaveChangesAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE file_manager.folders SET parent_id = {second.Id.Value} WHERE id = {first.Id.Value}",
                ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE file_manager.folders SET parent_id = {first.Id.Value} WHERE id = {second.Id.Value}",
                ct);
        }
        await using var readScope = Fixture.CreateScope();
        var repository = readScope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var missing = await repository.HasAncestorAsync(first.Id.Value, Guid.NewGuid(), ct);
        var existing = await repository.HasAncestorAsync(first.Id.Value, second.Id.Value, ct);
        var breadcrumbs = await repository.GetBreadcrumbsAsync(first.Id.Value, ct);

        breadcrumbs.Select(item => item.Id).ShouldBe([second.Id.Value, first.Id.Value]);
        missing.ShouldBeFalse();
        existing.ShouldBeTrue();
    }

    [Theory(DisplayName = "Folder contents check should match active contents when content state varies")]
    [InlineData("empty", false)]
    [InlineData("child", true)]
    [InlineData("pending", true)]
    [InlineData("deleting", true)]
    [InlineData("deleted-child", false)]
    [InlineData("deleted-file", false)]
    [InlineData("missing", false)]
    public async Task HasContentsAsync_Should_MatchActiveContents_When_ContentStateVaries(string kind, bool expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var folder = CreateFolder();
        var child = folder.CreateChild(FolderName.Create("Child").Value);
        var file = File.Create(FileName.Create("file.txt").Value, FileType.Avatar, userId: null).Value;
        file.MoveTo(folder);
        if (kind == "deleting")
        {
            file.BeginDeletion();
        }
        await using (var scope = Fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.Add(folder);
            var other = CreateFolder();
            db.AddRange(other, other.CreateChild(FolderName.Create("Other child").Value));
            if (kind is "child" or "deleted-child")
            {
                db.Add(child);
            }
            if (kind is "pending" or "deleting" or "deleted-file")
            {
                db.Add(file);
            }
            await db.SaveChangesAsync(ct);
        }
        if (kind is "deleted-child" or "deleted-file")
        {
            await using var scope = Fixture.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            if (kind == "deleted-child")
            {
                db.Remove(await db.Set<Folder>().SingleAsync(item => item.Id == child.Id, ct));
            }
            else
            {
                db.Remove(await db.Set<File>().SingleAsync(item => item.Id == file.Id, ct));
            }
            await db.SaveChangesAsync(ct);
        }
        await using var readScope = Fixture.CreateScope();
        var repository = readScope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var exists = await repository.HasContentsAsync(kind == "missing" ? Guid.NewGuid() : folder.Id.Value, ct);

        exists.ShouldBe(expected);
    }

    [Fact(DisplayName = "Folder contents page should sort and count both kinds when folder has mixed entries")]
    public async Task GetContentsPageAsync_Should_SortAndCountBothKinds_When_FolderHasMixedEntries()
    {
        var ct = TestContext.Current.CancellationToken;
        var folder = CreateFolder();
        var child = folder.CreateChild(FolderName.Create("Alpha").Value);
        var nested = child.CreateChild(FolderName.Create("Nested").Value);
        var other = CreateFolder();
        var outside = other.CreateChild(FolderName.Create("Outside").Value);
        var deleted = folder.CreateChild(FolderName.Create("Deleted").Value);
        var file = File.Create(FileName.Create("Zulu").Value, FileType.Avatar, userId: null).Value;
        file.MoveTo(folder).IsSuccess.ShouldBeTrue();
        await using (var scope = Fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.AddRange(folder, child, nested, other, outside, deleted, file);
            await db.SaveChangesAsync(ct);
            db.Remove(deleted);
            await db.SaveChangesAsync(ct);
        }
        await using var readScope = Fixture.CreateScope();
        var repository = readScope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();

        var filter = new FolderContentsFilter(FolderId: folder.Id.Value, AllowedFileTypes: [AppFileType.Avatar]);
        var page = await repository.GetContentsPageAsync(
            filter: filter,
            paginationParameters: new PaginationParameters(PageNumber: 2, PageSize: 1),
            sortingParameters: SortingParameters.Descending(nameof(FolderContentItemReadModel.Name)),
            cancellationToken: ct);
        var wrongType = await repository.GetContentsPageAsync(
            filter: filter with { AllowedFileTypes = [AppFileType.Personal] },
            paginationParameters: new PaginationParameters(),
            sortingParameters: SortingParameters.None,
            cancellationToken: ct);
        var wrongOwner = await repository.GetContentsPageAsync(
            filter: filter with { UserId = Guid.NewGuid() },
            paginationParameters: new PaginationParameters(),
            sortingParameters: SortingParameters.None,
            cancellationToken: ct);

        page.TotalCount.ShouldBe(2);
        page.PageNumber.ShouldBe(2);
        var item = page.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(file.Id.Value);
        item.IsFolder.ShouldBeFalse();
        item.ContentType.ShouldBeNull();
        wrongType.TotalCount.ShouldBe(0);
        wrongType.Items.ShouldBeEmpty();
        wrongOwner.TotalCount.ShouldBe(0);
        wrongOwner.Items.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Folder contents should be hidden when the parent changes after authorization")]
    [InlineData("deleted")]
    [InlineData("owner")]
    [InlineData("type")]
    public async Task GetContentsPageAsync_Should_HideEntries_When_TheParentChangesAfterAuthorization(string change)
    {
        var ct = TestContext.Current.CancellationToken;
        var owner = UserId.Create(Guid.NewGuid()).Value;
        var folder = Folder.Create(FolderName.Create("Documents").Value, FileType.Personal, owner).Value;
        var child = folder.CreateChild(FolderName.Create("Reports").Value);
        var file = File.Create(FileName.Create("Report.txt").Value, FileType.Personal, owner).Value;
        file.MoveTo(folder).IsSuccess.ShouldBeTrue();
        var folderId = folder.Id.Value;
        var filter = new FolderContentsFilter(folderId, [AppFileType.Personal], owner.Value);
        var pagination = new PaginationParameters();
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(folder, child, file);
        await db.SaveChangesAsync(ct);
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();
        var before = await repository.GetContentsPageAsync(filter, pagination, SortingParameters.None, ct);
        before.TotalCount.ShouldBe(2);

        FormattableString update = change switch
        {
            "deleted" => $"UPDATE file_manager.folders SET deleted_at = {DateTime.UnixEpoch} WHERE id = {folderId}",
            "owner" => $"UPDATE file_manager.folders SET user_id = {Guid.NewGuid()} WHERE id = {folderId}",
            _ => $"""
                UPDATE file_manager.folders
                SET allowed_file_type = {FileType.Avatar.Name}, user_id = NULL
                WHERE id = {folderId}
                """
        };
        await db.Database.ExecuteSqlInterpolatedAsync(update, ct);
        var after = await repository.GetContentsPageAsync(filter, pagination, SortingParameters.None, ct);

        after.TotalCount.ShouldBe(0);
        after.Items.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Root contents page should include loose files when no folders exist")]
    public async Task GetContentsPageAsync_Should_IncludeLooseFiles_When_NoFoldersExist()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = UserId.Create(Guid.NewGuid()).Value;
        var file = File.Create(name: FileName.Create("Root.txt").Value, type: FileType.Personal, userId: user).Value;
        await using (var scope = Fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.Add(file);
            await db.SaveChangesAsync(ct);
        }
        await using var readScope = Fixture.CreateScope();
        var repository = readScope.ServiceProvider.GetRequiredService<IFoldersReadRepository>();
        var filter = new FolderContentsFilter(AllowedFileTypes: [AppFileType.Personal], UserId: user.Value);

        var page = await repository.GetContentsPageAsync(
            filter: filter,
            paginationParameters: new PaginationParameters(),
            sortingParameters: SortingParameters.None,
            cancellationToken: ct);

        var pageWithoutAllowedTypes = await repository.GetContentsPageAsync(
            filter: new FolderContentsFilter(),
            paginationParameters: new PaginationParameters(),
            sortingParameters: SortingParameters.None,
            cancellationToken: ct);

        pageWithoutAllowedTypes.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(1);
        var item = page.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(file.Id.Value);
        item.UserId.ShouldBe(user.Value);
        item.IsFolder.ShouldBeFalse();
    }

    private static Folder CreateFolder()
    {
        return Folder.Create(FolderName.Create("Avatars").Value, FileType.Avatar, userId: null).Value;
    }

    private async Task<Folder> AddFolderAsync(string name, string type, Guid? userId, bool deleted = false)
    {
        var folder = Folder.Create(
            FolderName.Create(name).Value,
            FileType.FromName(type),
            userId is { } owner ? UserId.Create(owner).Value : null)
            .Value;
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext));
        repository.Add(folder);
        await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        if (deleted)
        {
            repository.Delete(folder);
            await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        return folder;
    }
}
