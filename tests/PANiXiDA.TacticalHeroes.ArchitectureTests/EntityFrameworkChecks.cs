using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

#pragma warning disable IDE0130 // Match the namespace of the packaged partial class.
namespace PANiXiDA.Core.ArchitectureTests.Generated;
#pragma warning restore IDE0130

public sealed partial class EntityFrameworkChecks
{
    static partial void Configure(EntityFrameworkOptions options)
    {
        options.Configuration["ConnectionStrings:PostgreSqlConnectionString"] =
            "Host=localhost;Database=architecture-tests";
        options.Configuration["FileManager:S3Storage:BucketName"] = "architecture-tests";
    }
}
