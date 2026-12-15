using PANiXiDA.Core.ArchitectureTests.DependencyInjection;

#pragma warning disable IDE0130 // Match the namespace of the packaged partial class.
namespace PANiXiDA.Core.ArchitectureTests.Generated;
#pragma warning restore IDE0130

public sealed partial class DependencyInjectionChecks
{
    static partial void Configure(DependencyInjectionOptions options)
    {
        InfrastructureCheckConfiguration.Configure(options);
    }
}

internal static class InfrastructureCheckConfiguration
{
    internal static void Configure(DependencyInjectionOptions options)
    {
        options.Configuration["ConnectionStrings:PostgreSqlConnectionString"] =
            "Host=localhost;Database=architecture-tests";
        options.Configuration["FileManager:S3Storage:BucketName"] = "architecture-tests";
    }
}
