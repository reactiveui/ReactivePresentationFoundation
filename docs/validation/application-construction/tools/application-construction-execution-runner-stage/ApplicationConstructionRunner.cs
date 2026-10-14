#:property TargetFramework=net10.0
#:property Nullable=enable
#:property ImplicitUsings=enable
#:property TreatWarningsAsErrors=true
#:property AnalysisLevel=latest
#:property AnalysisMode=Recommended

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class ApplicationConstructionRunner
{
    private const string Project = "tests/RPF.Application.Construction.Probe/RPF.Application.Construction.Probe.csproj";
    private const int BufferBytes = 65_536;
    private const long LogLimitBytes = 16 * 1024 * 1024;
    private static readonly string[] Frameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    private static readonly string[] SourceDirectories = ["src", "tests", "tools", "scripts", "schema", "native", "build"];
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "artifacts", "target", ".git", "TestResults" };
    private static readonly HashSet<string> Controls = new(StringComparer.OrdinalIgnoreCase)
    {
        "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", ".editorconfig",
        "NuGet.Config", "Directory.Build.rsp", "MSBuild.rsp",
    };
    private static readonly Case[] Cases =
    [
        new("current-in-derived-constructor", ["currentVisibleInsideGenuineDerivedConstructor", "derivedConstructorCompleted", "idempotentActivationPreserved"]),
        new("constructor-show-throw", ["originalConstructorExceptionPreserved", "genuinePublishedAppRecovered", "exactAttemptedAppRetainedAfterFactoryFailure",
            "allConstructorWindowsUnregistered", "actualHostsAllocated", "everyUnmanagedHostAllocationReleased", "firstCleanupFailureRetainedSeparately"]),
        new("duplicate-owner", ["sameThreadDuplicateRejected", "foreignThreadDuplicateRejected", "foreignActivationRejected", "startupAdmissionRejectedCallerOwnedCurrent",
            "callerCurrentUnchanged", "callerHostStillOpen", "callerDispatcherStillLive", "callerExplicitCleanupReleasedHost"]),
        new("foreign-factory-publication", ["foreignFactoryResultRejected", "foreignAppNotClaimedOrClosedByOtherDispatcher", "foreignOwnerCompletedOwnCleanup"]),
        new("caller-before-factory", ["factoryAdmissionRechecked", "callerAppNotClaimed", "callerCurrentPreserved", "callerDispatcherStillLive"]),
        new("failed-before-base-then-caller", ["originalPreBaseConstructorExceptionPreserved", "failedAttemptInitiallyHadNoPublishedApp", "completedTokenDidNotAdoptLaterCaller",
            "laterCallerCurrentPreserved", "laterCallerHostNotClosedByTokenCleanup", "callerDispatcherStillLive", "unownedAttemptRetainedNoCleanupFailure", "callerExplicitCleanupReleasedHost"]),
    ];

    private static async Task<int> Main(string[] args)
    {
        Options? options = null;
        JsonObject? receipt = null;
        try
        {
            options = ReadOptions(args);
            var sources = CaptureSources(options);
            var executable = HashFile(options.Dotnet);
            foreach (var expected in options.ExpectedSources)
            {
                var path = Path.GetFullPath(expected.Key, options.Root);
                Require(sources.TryGetValue(path, out var found) && found.Sha256 == expected.Value, "Expected source hash mismatch: " + path);
            }

            Require(!Path.Exists(options.Output), "Output must be a fresh directory.");
            Directory.CreateDirectory(options.Output);
            Save(Path.Combine(options.Output, "sources.json"), Map(sources));
            receipt = new JsonObject
            {
                ["schema"] = "application-construction-fresh-process-matrix-v1", ["status"] = "Running", ["startedUtc"] = Now(),
                ["root"] = options.Root, ["project"] = Project, ["dotnet"] = Guard(options.Dotnet, executable),
                ["sourceMap"] = Guard(Path.Combine(options.Output, "sources.json"), HashFile(Path.Combine(options.Output, "sources.json"))),
                ["sourceCount"] = sources.Count, ["sourceSha256"] = Digest(sources),
                ["configuration"] = options.Configuration.DeepClone(), ["runs"] = new JsonArray(), ["runtimes"] = new JsonObject(),
                ["maximumBytesPerLog"] = LogLimitBytes,
                ["limits"] = "Actual strict builds and fresh-process managed ownership observations; no native-window, WPF parity, GC-finalizer or performance result.",
            };
            Save(Path.Combine(options.Output, "matrix.json"), receipt);
            foreach (var framework in Frameworks)
            {
                string[] build = ["build", Project, "-c", "Release", "--no-restore", $"-p:TargetFramework={framework}", $"-p:TargetFrameworks={framework}",
                    "-p:TreatWarningsAsErrors=true", "-maxcpucount:1", "-p:UseSharedCompilation=false", "-nr:false", "-v:normal"];
                await Step(options, sources, executable, receipt, framework, "build", build, null, null).ConfigureAwait(false);
                var bundle = Path.Combine(options.Root, "tests", "RPF.Application.Construction.Probe", "bin", "Release", framework);
                var runtime = CaptureTree(bundle);
                var runtimeMap = Path.Combine(options.Output, "runtime-" + framework + ".json");
                Save(runtimeMap, Map(runtime));
                ((JsonObject)receipt["runtimes"]!)[framework] = new JsonObject
                {
                    ["map"] = Guard(runtimeMap, HashFile(runtimeMap)), ["directory"] = bundle, ["count"] = runtime.Count, ["snapshotSha256"] = Digest(runtime),
                };
                var dll = Path.Combine(bundle, "RPF.Application.Construction.Probe.dll");
                Require(File.Exists(dll), "Successful build did not produce its actual probe DLL.");
                foreach (var scenario in Cases)
                {
                    await Step(options, sources, executable, receipt, framework, scenario.Name, [dll, scenario.Name], scenario, runtime).ConfigureAwait(false);
                }
            }

            Verify(sources, CaptureSources(options), "Final sources");
            Require(HashFile(options.Dotnet) == executable, "Explicit dotnet changed.");
            receipt["status"] = "AllFourStrictBuildsAndTwentyFourFreshProcessesPassed";
            receipt["finishedUtc"] = Now();
            Save(Path.Combine(options.Output, "matrix.json"), receipt);
            Emit(new JsonObject { ["status"] = receipt["status"]!.DeepClone(), ["matrix"] = Path.Combine(options.Output, "matrix.json") });
            return 0;
        }
        catch (Exception error)
        {
            if (options is not null && receipt is not null)
            {
                receipt["status"] = "StoppedOnFailure";
                receipt["failure"] = error.ToString();
                receipt["finishedUtc"] = Now();
                Save(Path.Combine(options.Output, "matrix.json"), receipt);
            }

            using var stderr = Console.OpenStandardError();
            using var writer = new Utf8JsonWriter(stderr);
            new JsonObject { ["error"] = error.ToString() }.WriteTo(writer);
            writer.Flush();
            return 1;
        }
    }

    private static async Task Step(Options options, SortedDictionary<string, FileGuard> sources, FileGuard executable,
        JsonObject receipt, string framework, string name, string[] argv, Case? scenario, SortedDictionary<string, FileGuard>? runtime)
    {
        var record = new JsonObject
        {
            ["framework"] = framework, ["step"] = name, ["argv"] = Strings([options.Dotnet, .. argv]), ["startedUtc"] = Now(),
            ["freshCaseProcess"] = scenario is not null, ["timeoutSeconds"] = scenario is null ? options.BuildSeconds : options.CaseSeconds,
        };
        ((JsonArray)receipt["runs"]!).Add((JsonNode)record);
        Exception? failure = null;
        try
        {
            var before = CaptureSources(options);
            record["sourceSha256Before"] = Digest(before);
            Verify(sources, before, "Pre-step sources");
            Require(HashFile(options.Dotnet) == executable, "Explicit dotnet changed before step.");
            if (runtime is not null)
            {
                var observed = CaptureTree(Path.GetDirectoryName(argv[0])!);
                record["runtimeSha256Before"] = Digest(observed);
                Verify(runtime, observed, "Pre-case runtime");
            }

            Save(Path.Combine(options.Output, "matrix.json"), receipt);
            var prefix = framework + "-" + name;
            var stdout = Path.Combine(options.Output, prefix + ".stdout.log");
            var stderr = Path.Combine(options.Output, prefix + ".stderr.log");
            record["stdoutPath"] = stdout;
            record["stderrPath"] = stderr;
            var execution = await Execute(options, argv, stdout, stderr, scenario is null ? options.BuildSeconds : options.CaseSeconds).ConfigureAwait(false);
            record["exitCode"] = execution.ExitCode;
            record["elapsedSeconds"] = execution.Seconds;
            record["processId"] = execution.ProcessId;
            record["timedOut"] = execution.TimedOut;
            record["collectionFailure"] = execution.Failure;
            record["stdoutCompleteWithinLimit"] = execution.StdoutComplete;
            record["stderrCompleteWithinLimit"] = execution.StderrComplete;
            record["stdout"] = Guard(stdout, HashFile(stdout));
            record["stderr"] = Guard(stderr, HashFile(stderr));
            Require(execution.Failure is null && execution.StdoutComplete && execution.StderrComplete, "Process/log collection failed: " + prefix);
            Require(execution.ExitCode == 0, "Actual child exit was nonzero: " + prefix);
            if (scenario is null)
            {
                var summary = BuildSummary(stdout);
                record["observations"] = summary;
                Require(summary["succeeded"]?.GetValue<bool>() == true && summary["warnings"]?.GetValue<int>() == 0 && summary["errors"]?.GetValue<int>() == 0,
                    "Strict build requires its actual success footer and zero warnings/errors.");
            }
            else
            {
                var observed = JsonNode.Parse(File.ReadAllText(stdout)) as JsonObject ?? throw new InvalidOperationException("Probe stdout is not one JSON object.");
                Require(observed["scenario"]?.GetValue<string>() == scenario.Name, "Probe receipt scenario mismatch.");
                var requirements = observed["requirements"] as JsonObject ?? throw new InvalidOperationException("Probe requirements are missing.");
                Require(requirements.Count == scenario.Requirements.Length, "Probe requirement count changed.");
                foreach (var requirement in scenario.Requirements)
                {
                    Require(requirements[requirement]?.GetValue<bool>() == true, "Probe requirement failed/missing: " + requirement);
                }

                record["observations"] = observed;
            }
        }
        catch (Exception error)
        {
            record["failure"] = error.ToString();
            failure = error;
        }
        finally
        {
            try
            {
                var after = CaptureSources(options);
                record["sourceSha256After"] = Digest(after);
                Verify(sources, after, "Post-step sources");
                Require(HashFile(options.Dotnet) == executable, "Explicit dotnet changed after step.");
                if (runtime is not null)
                {
                    var observed = CaptureTree(Path.GetDirectoryName(argv[0])!);
                    record["runtimeSha256After"] = Digest(observed);
                    Verify(runtime, observed, "Post-case runtime");
                }

                record["guardsPassed"] = true;
            }
            catch (Exception error)
            {
                record["guardFailure"] = error.ToString();
                failure ??= error;
            }

            foreach (var stream in new[] { "stdout", "stderr" })
            {
                if (record[stream] is null && record[stream + "Path"] is JsonNode pathNode && File.Exists(pathNode.GetValue<string>()))
                {
                    var path = pathNode.GetValue<string>();
                    record[stream] = Guard(path, HashFile(path));
                    record[stream + "CollectionIncomplete"] = true;
                }
            }

            record["status"] = failure is null ? "Passed" : "Failed";
            record["finishedUtc"] = Now();
            Save(Path.Combine(options.Output, "matrix.json"), receipt);
            Emit(new JsonObject { ["framework"] = framework, ["step"] = name, ["status"] = record["status"]!.DeepClone(), ["exitCode"] = record["exitCode"]?.DeepClone() });
        }

        if (failure is not null) throw new InvalidOperationException("Matrix stopped at " + framework + " " + name + ".", failure);
    }

    private static async Task<Execution> Execute(Options options, string[] argv, string stdoutPath, string stderrPath, int seconds)
    {
        await using var output = new FileStream(stdoutPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, BufferBytes, useAsync: true);
        await using var errors = new FileStream(stderrPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, BufferBytes, useAsync: true);
        var start = new ProcessStartInfo(options.Dotnet) { WorkingDirectory = options.Root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in argv) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        var started = Stopwatch.GetTimestamp();
        Require(process.Start(), "Unable to start explicit dotnet process.");
        var processId = process.Id;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        var stdout = Pump(process.StandardOutput.BaseStream, output, deadline.Token);
        var stderr = Pump(process.StandardError.BaseStream, errors, deadline.Token);
        string? failure = null;
        var timedOut = false;
        try
        {
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).WaitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            failure = error.ToString();
            timedOut = error is OperationCanceledException && deadline.IsCancellationRequested;
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (Exception cleanup) { failure += "\nKill: " + cleanup; }
            try { await deadline.CancelAsync().ConfigureAwait(false); }
            catch (Exception cleanup) { failure += "\nCancellation cleanup: " + cleanup; }
            using var cleanupDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await process.WaitForExitAsync(cleanupDeadline.Token).ConfigureAwait(false); }
            catch (Exception cleanup) { failure += "\nExit cleanup: " + cleanup; }
            foreach (var reader in new[] { process.StandardOutput, process.StandardError })
            {
                try { reader.Dispose(); }
                catch (Exception cleanup) { failure += "\nPipe disposal: " + cleanup; }
            }
            try { await Task.WhenAll(stdout, stderr).WaitAsync(cleanupDeadline.Token).ConfigureAwait(false); }
            catch (Exception cleanup) { failure += "\nPipe cleanup: " + cleanup; }
        }

        await output.FlushAsync().ConfigureAwait(false);
        await errors.FlushAsync().ConfigureAwait(false);
        return new(process.HasExited ? process.ExitCode : null, processId, Stopwatch.GetElapsedTime(started).TotalSeconds, timedOut, failure,
            stdout.IsCompletedSuccessfully && stdout.Result, stderr.IsCompletedSuccessfully && stderr.Result);
    }

    private static async Task<bool> Pump(Stream input, Stream output, CancellationToken cancellation)
    {
        var buffer = new byte[BufferBytes];
        long observed = 0;
        long retained = 0;
        while (true)
        {
            var count = await input.ReadAsync(buffer, cancellation).ConfigureAwait(false);
            if (count == 0) return observed == retained;
            observed += count;
            var keep = (int)Math.Min(count, LogLimitBytes - retained);
            if (keep > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, keep), cancellation).ConfigureAwait(false);
                retained += keep;
            }
        }
    }

    private static JsonObject BuildSummary(string path)
    {
        var summary = new JsonObject();
        foreach (var line in File.ReadLines(path))
        {
            var text = line.Trim();
            if (text == "Build succeeded.") summary["succeeded"] = true;
            foreach (var (suffix, key) in new[] { (" Warning(s)", "warnings"), (" Error(s)", "errors") })
            {
                if (text.EndsWith(suffix, StringComparison.Ordinal) && int.TryParse(text.AsSpan(0, text.Length - suffix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var count))
                    summary[key] = count;
            }
        }

        return summary;
    }

    private static SortedDictionary<string, FileGuard> CaptureSources(Options options)
    {
        var result = new SortedDictionary<string, FileGuard>(StringComparer.Ordinal);
        foreach (var name in SourceDirectories)
        {
            var path = Path.Combine(options.Root, name);
            if (Directory.Exists(path)) Walk(path, result);
        }

        for (var directory = new DirectoryInfo(options.Root); directory is not null; directory = directory.Parent)
        {
            foreach (var path in Directory.EnumerateFiles(directory.FullName))
            {
                if (Controls.Contains(Path.GetFileName(path)) || (directory.FullName == options.Root && Path.GetExtension(path) is ".sln" or ".slnx"))
                    result[path] = HashFile(path);
            }
        }

        result[options.Config] = HashFile(options.Config);
        Require(result[options.Config] == options.ConfigGuard, "Configuration changed after admission.");
        result[SelfPath()] = HashFile(SelfPath());
        return result;
    }

    private static SortedDictionary<string, FileGuard> CaptureTree(string directory)
    {
        Require(Directory.Exists(directory), "Runtime bundle directory is missing: " + directory);
        var result = new SortedDictionary<string, FileGuard>(StringComparer.Ordinal);
        Walk(directory, result);
        Require(result.Count > 0, "Runtime bundle is empty.");
        return result;
    }

    private static void Walk(string directory, SortedDictionary<string, FileGuard> result)
    {
        Require((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0, "Linked source/runtime directory: " + directory);
        foreach (var path in Directory.EnumerateFiles(directory)) result[path] = HashFile(path);
        foreach (var path in Directory.EnumerateDirectories(directory)) if (!Excluded.Contains(Path.GetFileName(path))) Walk(path, result);
    }

    private static FileGuard HashFile(string path)
    {
        var file = new FileInfo(path);
        Require(file.Exists && (file.Attributes & FileAttributes.ReparsePoint) == 0, "Missing/linked guard file: " + path);
        var bytes = file.Length;
        var written = file.LastWriteTimeUtc;
        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        file.Refresh();
        Require(file.Exists && file.Length == bytes && file.LastWriteTimeUtc == written, "File changed while hashing: " + path);
        return new(hash, bytes);
    }

    private static void Verify(SortedDictionary<string, FileGuard> expected, SortedDictionary<string, FileGuard> actual, string scope)
    {
        Require(expected.Count == actual.Count, scope + ": file set/count changed.");
        foreach (var entry in expected) Require(actual.TryGetValue(entry.Key, out var observed) && observed == entry.Value, scope + ": " + entry.Key);
    }

    private static string Digest(SortedDictionary<string, FileGuard> map)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in map) hash.AppendData(Encoding.UTF8.GetBytes(entry.Key + "\n" + entry.Value.Sha256 + "\n" + entry.Value.Bytes.ToString(CultureInfo.InvariantCulture) + "\n"));
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static JsonObject Map(SortedDictionary<string, FileGuard> files)
    {
        var result = new JsonObject();
        foreach (var entry in files) result[entry.Key] = Guard(entry.Key, entry.Value);
        return result;
    }

    private static JsonObject Guard(string path, FileGuard guard) => new() { ["path"] = path, ["sha256"] = guard.Sha256, ["bytes"] = guard.Bytes };
    private static JsonArray Strings(IEnumerable<string> values) { var result = new JsonArray(); foreach (var value in values) result.Add((JsonNode)JsonValue.Create(value)!); return result; }
    private static string Now() => TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
    private static string SelfPath([CallerFilePath] string path = "") => Path.GetFullPath(path);

    private static void Save(string path, JsonObject value)
    {
        var temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true })) value.WriteTo(writer);
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void Emit(JsonObject value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream)) value.WriteTo(writer);
        Console.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
    }

    private static Options ReadOptions(string[] args)
    {
        Require(args.Length == 2 && args[0] == "--config", "Usage: dotnet run --file runner.cs -- --config ABSOLUTE_JSON");
        var config = Absolute(args[1]);
        var guard = HashFile(config);
        var settings = JsonNode.Parse(File.ReadAllText(config)) as JsonObject ?? throw new InvalidOperationException("Configuration must be an object.");
        Require(HashFile(config) == guard, "Configuration changed during parsing.");
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "root", "dotnet", "output", "buildTimeoutSeconds", "caseTimeoutSeconds", "expectedSources" };
        foreach (var setting in settings) Require(allowed.Contains(setting.Key), "Unknown config setting: " + setting.Key);
        var root = Absolute(Text(settings, "root"));
        var dotnet = Absolute(Text(settings, "dotnet"));
        var output = Absolute(Text(settings, "output"));
        Require(File.Exists(Path.Combine(root, Project)) && File.Exists(dotnet), "Actual source project/explicit dotnet must exist.");
        var relative = Path.GetRelativePath(root, output);
        Require(relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative), "Output must be outside the guarded source root.");
        Require(settings["expectedSources"] is JsonObject { Count: > 0 }, "Explicit expectedSources are required.");
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in (JsonObject)settings["expectedSources"]!)
        {
            var hash = entry.Value?.GetValue<string>() ?? throw new InvalidOperationException("Null expected hash.");
            Require(hash.Length == 64 && hash.All(Uri.IsHexDigit), "Expected source hash must be SHA-256 hex.");
            expected.Add(entry.Key, hash.ToLowerInvariant());
        }

        return new(root, dotnet, output, config, guard, settings, expected, Bound(settings, "buildTimeoutSeconds", 900, 7_200), Bound(settings, "caseTimeoutSeconds", 30, 300));
    }

    private static string Absolute(string path) { Require(Path.IsPathFullyQualified(path), "Use an absolute path: " + path); return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)); }
    private static string Text(JsonObject settings, string name) => settings[name]?.GetValue<string>() ?? throw new InvalidOperationException("Missing config path: " + name);
    private static int Bound(JsonObject settings, string name, int fallback, int maximum) { var value = settings[name]?.GetValue<int>() ?? fallback; Require(value >= 1 && value <= maximum, "Invalid bounded timeout: " + name); return value; }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private readonly record struct FileGuard(string Sha256, long Bytes);
    private readonly record struct Execution(int? ExitCode, int ProcessId, double Seconds, bool TimedOut, string? Failure, bool StdoutComplete, bool StderrComplete);
    private sealed record Case(string Name, string[] Requirements);
    private sealed record Options(string Root, string Dotnet, string Output, string Config, FileGuard ConfigGuard, JsonObject Configuration,
        Dictionary<string, string> ExpectedSources, int BuildSeconds, int CaseSeconds);
}
