using System.Diagnostics;
using System.Text.Json;
using static Contract;

internal static class ChildProcess
{
    internal static async Task Run(
        string source,
        string output,
        Dictionary<string, object?> receipt,
        List<object> steps,
        Dictionary<string, string> baseline,
        string id,
        string[] argv)
    {
        var stdout = Path.Combine(output, id + ".stdout.log");
        var stderr = Path.Combine(output, id + ".stderr.log");
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = source,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var arg in argv) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Child process did not start.");
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        Task? copyOut = null;
        Task? copyErr = null;
        var timedOut = false;
        try
        {
            copyOut = Pump(process.StandardOutput.BaseStream, stdout);
            copyErr = Pump(process.StandardError.BaseStream, stderr);
            try
            {
                await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                timedOut = true;
            }
        }
        finally
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                try
                {
                    if (copyOut is not null) await copyOut.ConfigureAwait(false);
                }
                finally
                {
                    if (copyErr is not null) await copyErr.ConfigureAwait(false);
                }
            }
        }

        steps.Add(new { id, executable = "dotnet", argv, directory = source, exitCode = process.ExitCode, timedOut, stdout = Guard(stdout), stderr = Guard(stderr) });
        File.WriteAllText(Path.Combine(output, "receipt.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
        Require(!timedOut && process.ExitCode == 0, "Actual process failed: " + id);
        Require(baseline.All(p => HashFile(p.Key) == p.Value), "Guarded source changed during process.");
    }

    private static async Task Pump(Stream input, string destination)
    {
        await using var output = File.Create(destination);
        await input.CopyToAsync(output).ConfigureAwait(false);
    }
}
