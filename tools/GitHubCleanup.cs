using System.Diagnostics;
using System.Text.Json;

namespace ReactivePresentationFoundation.Tools;

internal sealed class GitHubCleanup
{
    private const string Repository = "ChrisPulman/ReactivePresentationFoundation";

    private static async Task Main()
    {
        using var pages = JsonDocument.Parse(await Run(["api", $"repos/{Repository}/actions/artifacts", "--paginate", "--slurp"]));
        var removed = 0;
        foreach (var page in pages.RootElement.EnumerateArray())
        {
            foreach (var artifact in page.GetProperty("artifacts").EnumerateArray())
            {
                if (artifact.GetProperty("name").GetString() is "portable-transport" or "sdk-packages")
                {
                    var id = artifact.GetProperty("id").GetInt64();
                    await Run(["api", "--method", "DELETE", $"repos/{Repository}/actions/artifacts/{id}"]);
                    removed++;
                }
            }
        }

        await Run(["cache", "delete", "--all", "--repo", Repository]);
        Console.WriteLine($"Removed {removed} obsolete SDK/transport artifacts and build caches before fresh CI.");
    }

    private static async Task<string> Run(string[] arguments)
    {
        var start = new ProcessStartInfo("gh")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start gh.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException(await error);

        return await output;
    }
}
