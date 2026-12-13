using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal static class SdkQuery
{
    private const string HostVariable = "DOTNET_HOST_PATH";
    private const string Executable = "dotnet";
    private const string RuntimeToRoot = "../../..";

    internal static string HostPath(string? host, string runtime, bool windows)
    {
        if (host != null && Path.IsPathFullyQualified(host))
        {
            return host;
        }

        var file = windows ? Executable + ".exe" : Executable;
        return Path.GetFullPath(Path.Combine(RuntimeToRoot, file), runtime);
    }

    internal static string Run(string path, string command, params string[] arguments)
    {
        var host = HostPath(Environment.GetEnvironmentVariable(HostVariable), RuntimeEnvironment.GetRuntimeDirectory(), OperatingSystem.IsWindows());
        var start = new ProcessStartInfo(host)
        {
            WorkingDirectory = Path.GetDirectoryName(path)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add(command);
        start.ArgumentList.Add(path);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        var error = errors.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Failed to read '{path}' with {Executable} {command}. {error} {output}".Trim());
        }

        return output;
    }
}
