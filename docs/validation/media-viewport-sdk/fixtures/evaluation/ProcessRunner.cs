using System.Diagnostics;
using System.Text.Json.Nodes;

namespace SDKVerification;

internal sealed class ProcessResult(int exitCode, string stdout, string stderr, JsonObject record)
{
    internal int ExitCode { get; } = exitCode;

    internal string Stdout { get; } = stdout;

    internal string Stderr { get; } = stderr;

    internal JsonObject Record { get; } = record;
}

internal static class ProcessRunner
{
    private const int DeadlineSeconds = 120;

    internal static async Task<ProcessResult> RunAsync(RunContext context, string id, IEnumerable<string> arguments)
    {
        var directory = Path.Combine(context.Output, id);
        Directory.CreateDirectory(directory);
        var argumentList = arguments.ToArray();
        var record = Command(id, directory, argumentList);
        var project = argumentList[1];
        var projectSha = Program.Hash(project);
        record["projectBefore"] = Program.Identity(project);
        context.Cases.Add((JsonNode)record);
        Program.WriteJson(Path.Combine(directory, "command.json"), record);
        context.Save();
        var start = StartInfo(context.Output, argumentList);
        using var process = new Process { StartInfo = start };
        Program.Require(process.Start(), "dotnet process did not start.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(DeadlineSeconds));
        try
        {
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            record["timedOut"] = true;
            context.Save();
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(DeadlineSeconds)).ConfigureAwait(false);
        }

        var outText = await stdout.WaitAsync(TimeSpan.FromSeconds(DeadlineSeconds)).ConfigureAwait(false);
        var errText = await stderr.WaitAsync(TimeSpan.FromSeconds(DeadlineSeconds)).ConfigureAwait(false);
        await File.WriteAllTextAsync(Path.Combine(directory, "stdout.log"), outText).ConfigureAwait(false);
        await File.WriteAllTextAsync(Path.Combine(directory, "stderr.log"), errText).ConfigureAwait(false);
        record["exitCode"] = process.ExitCode;
        record["stdout"] = Program.Identity(Path.Combine(directory, "stdout.log"));
        record["stderr"] = Program.Identity(Path.Combine(directory, "stderr.log"));
        record["projectAfter"] = Program.Identity(project);
        context.Save();
        Program.Require(Program.Hash(project) == projectSha, $"Project changed during child execution: {project}");
        Program.Require(record["timedOut"]!.GetValue<bool>() == false, $"Child deadline exceeded: {id}");
        return new ProcessResult(process.ExitCode, outText, errText, record);
    }

    private static ProcessStartInfo StartInfo(string directory, string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        return start;
    }

    private static JsonObject Command(string id, string directory, string[] arguments)
    {
        var values = new JsonArray();
        foreach (var argument in arguments)
        {
            values.Add((JsonNode?)JsonValue.Create(argument));
        }

        return new JsonObject
        {
            ["id"] = id,
            ["executable"] = "dotnet",
            ["argumentList"] = values,
            ["directory"] = directory,
            ["deadlineSeconds"] = DeadlineSeconds,
            ["timedOut"] = false,
            ["verification"] = "Pending",
        };
    }
}
