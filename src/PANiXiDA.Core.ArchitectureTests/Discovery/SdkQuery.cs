using System.Diagnostics;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal static class SdkQuery
{
    private const string Executable = "dotnet";

    internal static string Run(string path, string command, params string[] arguments)
    {
        var start = new ProcessStartInfo(Executable)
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
