namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Definitions;

internal sealed record ModuleArchitecture(
    string Name,
    string ContractsAssemblyName,
    string InfrastructureAssemblyName,
    string PresentationAssemblyName);
