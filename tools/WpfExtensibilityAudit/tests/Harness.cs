using System.Diagnostics;
using System.Text.Json;

internal static class Harness
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length is < 3 or > 4) throw new ArgumentException("Usage: Harness audit.dll pinned-reference-paths.txt NEW-output [fixtures-directory]");
        var audit = Path.GetFullPath(args[0]);
        var references = Path.GetFullPath(args[1]);
        var output = Path.GetFullPath(args[2]);
        var fixtures = Path.GetFullPath(args.Length == 4 ? args[3] : Path.Combine("tools", "WpfExtensibilityAudit", "tests"));
        if (Directory.Exists(output)) throw new IOException("Output directory must be new.");
        Directory.CreateDirectory(output);
        var variants = new[] { "baseline", "sealed", "static", "changed-slot", "lost-type", "added-missing-type", "inherited", "parameter-flags" };
        foreach (var variant in variants) await BuildFixture(fixtures, output, variant);
        await Audit(audit, references, output, "baseline", "baseline-report", null, 0);
        await Audit(audit, references, output, "baseline", "unchanged-gate", "baseline-report", 0);
        await Audit(audit, references, output, "inherited", "inherited-report", null, 0);
        VerifyInherited(output);
        await Audit(audit, references, output, "sealed", "sealed-report", null, 0);
        await RejectCases(audit, references, output);
        var result = new { passed = true, fixtureBuilds = variants.Length, unchangedDebtAccepted = true, inheritedHookNotMissing = true, restrictiveSealingRejectedEvenWhenBaselined = true, staticRestrictionRejected = true, knownWrongSlotChangeRejected = true, parameterFlagsChangeRejected = true, matchedTypeLossRejected = true, newlyMatchedMissingHooksRejected = true };
        await File.WriteAllTextAsync(Path.Combine(output, "RESULT.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(result));
        return 0;
    }

    private static async Task BuildFixture(string fixtures, string output, string variant)
    {
        var directory = Path.Combine(output, variant);
        var arguments = new[] { "build", Path.Combine(fixtures, "Fixture.csproj"), "-c", "Release", "--disable-build-servers", "-m:1", "-p:UseSharedCompilation=false", "-warnaserror", "-p:FixtureSource=" + Path.Combine(fixtures, variant + ".cs.txt"), "-p:OutputPath=" + Path.Combine(directory, "bin") + Path.DirectorySeparatorChar, "-p:BaseIntermediateOutputPath=" + Path.Combine(directory, "obj") + Path.DirectorySeparatorChar, "-p:MSBuildProjectExtensionsPath=" + Path.Combine(directory, "obj") + Path.DirectorySeparatorChar };
        var exitCode = await Run(arguments, Path.Combine(output, variant + "-build"), TimeSpan.FromSeconds(120));
        if (exitCode != 0) throw new InvalidOperationException($"Fixture {variant} failed to build with exit code {exitCode}.");
        await File.WriteAllTextAsync(Path.Combine(output, variant + "-paths.txt"), Path.Combine(directory, "bin", "AuditFixture.dll") + Environment.NewLine);
    }

    private static async Task RejectCases(string audit, string references, string output)
    {
        await Audit(audit, references, output, "sealed", "sealing-even-if-baselined", "sealed-report", 1);
        await Audit(audit, references, output, "static", "static-restriction", "baseline-report", 1);
        await Audit(audit, references, output, "changed-slot", "known-debt-shape-changed", "baseline-report", 1);
        await Audit(audit, references, output, "parameter-flags", "parameter-attributes-changed", "baseline-report", 1);
        await Audit(audit, references, output, "lost-type", "matched-type-lost", "baseline-report", 1);
        await Audit(audit, references, output, "added-missing-type", "new-matched-type-with-missing-hook", "baseline-report", 1);
    }

    private static async Task Audit(string audit, string references, string output, string variant, string name, string? baseline, int expected)
    {
        var arguments = new List<string> { audit, Path.Combine(output, variant + "-paths.txt"), references, Path.Combine(output, name) };
        if (baseline is not null) arguments.Add(Path.Combine(output, baseline, "gate-baseline.json"));
        var actual = await Run(arguments, Path.Combine(output, name + "-process"), TimeSpan.FromSeconds(20));
        if (actual != expected) throw new InvalidOperationException($"Audit {name}: expected exit {expected}, actual {actual}.");
        if (baseline is null) return;
        using var receipt = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(output, name, "regression-gate.json")));
        if (receipt.RootElement.GetProperty("passed").GetBoolean() != (expected == 0)) throw new InvalidDataException("Gate receipt and exit code disagree: " + name);
    }

    private static void VerifyInherited(string output)
    {
        using var findings = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "inherited-report", "findings.json")));
        var falseFinding = findings.RootElement.EnumerateArray().Any(f => f.GetProperty("Type").GetString() == "System.Windows.ResourceDictionary" && f.GetProperty("Member").GetString()!.StartsWith("OnGettingValue", StringComparison.Ordinal));
        if (falseFinding) throw new InvalidDataException("An inherited available hook was reported as missing.");
        var rows = File.ReadLines(Path.Combine(output, "inherited-report", "missing-protected-hook-declarations.jsonl"));
        var available = rows.Any(line =>
        {
            using var row = JsonDocument.Parse(line);
            return row.RootElement.GetProperty("type").GetString() == "System.Windows.ResourceDictionary" && row.RootElement.GetProperty("declaration").GetProperty("Name").GetString() == "OnGettingValue" && row.RootElement.GetProperty("classification").GetString() == "declarationAbsentButAvailableThroughBase";
        });
        if (!available) throw new InvalidDataException("Inherited hook availability receipt is missing.");
    }

    private static async Task<int> Run(IEnumerable<string> arguments, string receipt, TimeSpan timeout)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        start.Environment["DOTNET_GCHeapHardLimit"] = "0x20000000";
        await File.WriteAllTextAsync(receipt + "-command.json", JsonSerializer.Serialize(new { executable = start.FileName, arguments = start.ArgumentList.ToArray(), timeoutSeconds = timeout.TotalSeconds }));
        using var process = new Process { StartInfo = start };
        if (!process.Start()) throw new InvalidOperationException("Could not start dotnet.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        var wait = process.WaitForExitAsync();
        var timedOut = await Task.WhenAny(wait, Task.Delay(timeout)) != wait;
        if (timedOut)
        {
            process.Kill(entireProcessTree: true);
            await wait.WaitAsync(TimeSpan.FromSeconds(5));
        }
        else await wait;
        var streams = await Task.WhenAll(stdout, stderr).WaitAsync(TimeSpan.FromSeconds(5));
        await File.WriteAllTextAsync(receipt + "-stdout.txt", streams[0]);
        await File.WriteAllTextAsync(receipt + "-stderr.txt", streams[1]);
        await File.WriteAllTextAsync(receipt + "-status.json", JsonSerializer.Serialize(new { process.ExitCode, timedOut }));
        if (timedOut) throw new TimeoutException("Child process exceeded its bound: " + receipt);
        return process.ExitCode;
    }
}
