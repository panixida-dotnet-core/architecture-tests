namespace PANiXiDA.Core.ArchitectureTests.Validation;

/// <summary>Identifies an independently reported architecture check.</summary>
public enum ArchitectureRule
{
    /// <summary>Domain layer should not depend on outer layers when validated.</summary>
    DomainDependencies,

    /// <summary>Contracts layer should not depend on module layers or host when validated.</summary>
    ContractsDependencies,

    /// <summary>Application layer should depend only on domain and shared abstractions when validated.</summary>
    ApplicationDependencies,

    /// <summary>Infrastructure layer should not depend on presentation or host when validated.</summary>
    InfrastructureDependencies,

    /// <summary>Presentation layer should not depend on domain infrastructure or host when validated.</summary>
    PresentationDependencies,

    /// <summary>Contracts layer should only be used by infrastructure presentation and host when validated.</summary>
    ContractsConsumers,

    /// <summary>Common layer should not depend on module layers or host when validated.</summary>
    CommonDependencies,

    /// <summary>Modules should have host configurations in modules directory when discovered.</summary>
    HostConfigurations,

    /// <summary>Module layers should not depend on other module internals when validated.</summary>
    ModuleIsolation,

    /// <summary>Modules must have all required layer assemblies and solution projects.</summary>
    ModuleCompleteness,

    /// <summary>Module project references must satisfy required and allowed dependencies.</summary>
    ModuleReferences,

    /// <summary>Contracts projects should not reference other projects when validated.</summary>
    ContractsReferences,

    /// <summary>Projects should use contracts only from infrastructure presentation and host when validated.</summary>
    ContractsReferenceConsumers,

    /// <summary>Common project should not reference other projects when validated.</summary>
    CommonReferences,

    /// <summary>Each public module API must have one implementation in its own Presentation assembly.</summary>
    ModuleApiImplementations
}
