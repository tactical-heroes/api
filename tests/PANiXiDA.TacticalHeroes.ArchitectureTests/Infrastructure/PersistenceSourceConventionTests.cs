using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.Domain.Abstractions;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.DbContexts;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Mapping;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Models;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Sorting;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Write;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class PersistenceSourceConventionTests
{
    [Theory(DisplayName = "Persistence types should have source declarations when infrastructure is scanned")]
    [InlineData(typeof(IRepository<,>))]
    [InlineData(typeof(IReadRepository<>))]
    [InlineData(typeof(IReadModelMapper<,,>))]
    [InlineData(typeof(IReadModelSorting<>))]
    [InlineData(typeof(ReadDbModel<>))]
    [InlineData(typeof(AuditableEntityConfiguration<>))]
    [InlineData(typeof(IEntityTypeConfiguration<>))]
    [InlineData(typeof(ReadDbContext<>))]
    [InlineData(typeof(WriteDbContext<>))]
    public void PersistenceTypes_Should_HaveSourceDeclarations_When_InfrastructureIsScanned(Type contract)
    {
        var types = InfrastructurePersistenceConvention.GetConcreteInfrastructureTypes(type =>
            contract.IsInterface
                ? InfrastructurePersistenceConvention.GetClosedGenericInterface(type, contract) is not null
                : InfrastructurePersistenceConvention.GetClosedGenericBaseType(type, contract) is not null);

        Assert.NotEmpty(types);
        foreach (var type in types)
        {
            var directory = InfrastructurePersistenceConvention.GetProjectDirectory(type);
            var files = InfrastructurePersistenceConvention.FindSourceFiles(type);

            Assert.True(files.Length > 0, $"{type.FullName} must have a source declaration.");
            foreach (var file in files)
            {
                var path = Path.GetRelativePath(directory, file);
                Assert.DoesNotContain("Migrations", path.Split(Path.DirectorySeparatorChar));
            }
        }
    }

    [Fact(DisplayName = "Migrations or snapshots should have source declarations when infrastructure is scanned")]
    public void MigrationsOrSnapshots_Should_HaveSourceDeclarations_When_InfrastructureIsScanned()
    {
        var types = InfrastructurePersistenceConvention.GetConcreteInfrastructureTypes(type =>
            typeof(Migration).IsAssignableFrom(type) || typeof(ModelSnapshot).IsAssignableFrom(type));

        Assert.NotEmpty(types);
        Assert.All(types, type => Assert.NotEmpty(InfrastructurePersistenceConvention.FindSourceFiles(type)));
    }
}
