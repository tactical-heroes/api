using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

namespace PANiXiDA.Core.ArchitectureTests.Generated;

public sealed partial class EntityFrameworkChecks
{
    static partial void Configure(EntityFrameworkOptions options)
    {
        options.Configuration["ConnectionStrings:PostgreSqlConnectionString"] =
            "Host=localhost;Database=architecture-tests";
        options.Configuration["FileManager:S3Storage:BucketName"] = "architecture-tests";
    }
}
