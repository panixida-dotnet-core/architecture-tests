namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed record ProductionAssembly(
    string Directory,
    string FileName,
    string[] References,
    HashSet<string> Types);
