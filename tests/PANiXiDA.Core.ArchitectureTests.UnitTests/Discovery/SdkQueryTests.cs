using PANiXiDA.Core.ArchitectureTests.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class SdkQueryTests
{
    [Fact(DisplayName = "SDK queries use the supplied absolute dotnet host or the host beside the shared runtime")]
    public void HostPath_WithDifferentRuntimeLayouts_UsesAnAbsoluteExecutable()
    {
        var root = Path.GetFullPath("installation");
        var runtime = Path.Combine(root, "shared", "Microsoft.NETCore.App", "10.0.0");
        var customHost = Path.GetFullPath("custom/dotnet");

        SdkQuery.HostPath(customHost, runtime, false).ShouldBe(customHost);
        SdkQuery.HostPath(null, runtime, false).ShouldBe(Path.Combine(root, "dotnet"));
        SdkQuery.HostPath("relative/dotnet", runtime, true).ShouldBe(Path.Combine(root, "dotnet.exe"));
    }
}
