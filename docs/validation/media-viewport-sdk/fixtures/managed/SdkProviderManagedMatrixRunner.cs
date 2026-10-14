#:property TargetFramework=net10.0
#:property Nullable=enable
#:property ImplicitUsings=enable
#:property TreatWarningsAsErrors=true
#:property AnalysisLevel=latest
#:property AnalysisMode=Recommended

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class SdkProviderManagedMatrixRunner
{
    private const int BufferBytes = 65_536;
    private const int CleanupSeconds = 5;
    private const long MaximumLogBytes = 64 * 1024 * 1024;
    private static readonly string[] AllowedFrameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    private static readonly HashSet<string> AllowedProjects = new(StringComparer.Ordinal)
    {
        "tests/RPF.Media.Rust.Tests/RPF.Media.Rust.Tests.csproj",
        "tests/RPF.Viewport.Rust.Tests/RPF.Viewport.Rust.Tests.csproj",
        "tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj",
        "tests/RPF.Media.Tests/RPF.Media.Tests.csproj",
        "tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj",
    };
    private static readonly string[] SourceDirectories = ["src", "tests", "tools", "scripts", "schema", "native", "build"];
    private static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "artifacts", "target", ".git",
    };
    private static readonly HashSet<string> ControlNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json",
        ".editorconfig", "NuGet.Config", "NuGet.config", "Directory.Build.rsp", "MSBuild.rsp",
    };

    public static async Task<int> Main(string[] args)
    {
        Options? options = null;
        JsonObject? ledger = null;
        try
        {
            options = ReadOptions(args);
            var inputs = CaptureInputs(options);
            Require(inputs[options.ConfigPath] == options.ParsedConfigGuard, "Configuration changed after parsing and before admission.");
            var executable = HashFile(options.Dotnet);
            Require(!Path.Exists(options.Output), "Output already exists; select a new owned directory.");
            Directory.CreateDirectory(options.Output);
            var sourceMapPath = Path.Combine(options.Output, "sources.json");
            SaveJson(sourceMapPath, GuardMap(inputs), overwrite: false);
            ledger = new JsonObject
            {
                ["schema"] = "rpf-sdk-provider-managed-matrix-v1",
                ["status"] = "Running",
                ["scope"] = "Sequential strict managed-provider builds and actual built-DLL tests; no native, browser, parity or performance evidence",
                ["startedUtc"] = Now(),
                ["root"] = options.Root,
                ["output"] = options.Output,
                ["runnerArgv"] = Strings(args),
                ["configuration"] = options.Configuration.DeepClone(),
                ["host"] = new JsonObject
                {
                    ["runtime"] = RuntimeInformation.FrameworkDescription,
                    ["os"] = RuntimeInformation.OSDescription,
                    ["architecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                },
                ["dotnet"] = Guard(options.Dotnet, executable),
                ["sourceMap"] = Guard(sourceMapPath, HashFile(sourceMapPath)),
                ["sourceCount"] = inputs.Count,
                ["inputSnapshotSha256"] = Digest(inputs),
                ["runtimeBundles"] = new JsonObject(),
                ["maximumBytesPerLog"] = MaximumLogBytes,
                ["runs"] = new JsonArray(),
            };
            Save(options.Output, ledger, overwrite: false);
            foreach (var project in options.Projects)
            {
              foreach (var framework in project.Frameworks)
              {
                string[] build =
                [
                    "build", project.Project, "-c", "Release", "--no-restore",
                    $"-p:TargetFramework={framework}", $"-p:TargetFrameworks={framework}",
                    "-p:TreatWarningsAsErrors=true", "-maxcpucount:1", "-p:UseSharedCompilation=false", "-nr:false", "-v:normal",
                ];
                await RunStep(options, inputs, executable, ledger, project, framework, "build", build, null).ConfigureAwait(false);
                var bundleDirectory = BundleDirectory(options, project, framework);
                var dll = Path.Combine(bundleDirectory, project.Name + ".dll");
                Require(File.Exists(dll), "Successful build did not produce the required actual test DLL: " + dll);
                var bundle = CaptureBundle(bundleDirectory);
                var runtimeMapPath = Path.Combine(options.Output, "runtime-" + project.Name + "-" + framework + ".json");
                SaveJson(runtimeMapPath, GuardMap(bundle), overwrite: false);
                ((JsonObject)ledger["runtimeBundles"]!)[project.Name + "/" + framework] = new JsonObject
                {
                    ["directory"] = bundleDirectory,
                    ["map"] = Guard(runtimeMapPath, HashFile(runtimeMapPath)),
                    ["fileCount"] = bundle.Count,
                    ["snapshotSha256"] = Digest(bundle),
                    ["actualTestModule"] = ModuleIdentity(dll),
                    ["managedModuleIdentities"] = ModuleMap(bundle),
                };
                Save(options.Output, ledger);
                await RunStep(options, inputs, executable, ledger, project, framework, "test", [dll], bundle).ConfigureAwait(false);
              }
            }

            VerifySnapshot(inputs, CaptureInputs(options), "Final source/configuration closure");
            VerifyExecutable(options, executable);
            ledger["status"] = "AllRequestedStrictBuildsAndTestsPassed";
            ledger["sourceUnchangedAcrossMatrix"] = true;
            ledger["finishedUtc"] = Now();
            Save(options.Output, ledger);
            Emit(new JsonObject { ["status"] = ledger["status"]!.DeepClone(), ["matrix"] = Path.Combine(options.Output, "matrix.json") });
            return 0;
        }
        catch (Exception exception)
        {
            if (options is not null && ledger is not null)
            {
                ledger["status"] = "StoppedOnFailure";
                ledger["failure"] = exception.ToString();
                ledger["finishedUtc"] = Now();
                Save(options.Output, ledger);
            }

            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static async Task RunStep(Options options, SortedDictionary<string, FileGuard> baseline, FileGuard executable, JsonObject ledger, ProjectOptions project, string framework, string kind, string[] argv, SortedDictionary<string, FileGuard>? expectedBundle)
    {
        var record = new JsonObject
        {
            ["framework"] = framework, ["kind"] = kind, ["project"] = project.Project,
            ["argv"] = Strings([options.Dotnet, .. argv]), ["workingDirectory"] = options.Root,
            ["expectedCount"] = kind == "test" ? project.ExpectedCounts[framework] : null,
            ["timeoutSeconds"] = kind == "build" ? options.BuildTimeout : options.TestTimeout,
            ["exitCode"] = null,
            ["reusedExecution"] = false, ["startedUtc"] = Now(),
        };
        ((JsonArray)ledger["runs"]!).Add((JsonNode)record);
        Save(options.Output, ledger);
        var bundleDirectory = BundleDirectory(options, project, framework);
        Exception? stepFailure = null;
        string? stdoutPath = null;
        string? stderrPath = null;
        long? processStarted = null;
        try
        {
            var before = CaptureInputs(options);
            record["inputSnapshotSha256Before"] = Digest(before);
            VerifySnapshot(baseline, before, "Pre-step source/configuration closure");
            VerifyExecutable(options, executable);
            record["inputsVerifiedBefore"] = true;
            if (kind == "test")
            {
                var beforeBundle = CaptureBundle(bundleDirectory);
                record["runtimeBundleDirectory"] = bundleDirectory;
                record["runtimeBundleSha256Before"] = Digest(beforeBundle);
                Require(expectedBundle is not null, "Test step requires the post-build runtime baseline.");
                VerifySnapshot(expectedBundle!, beforeBundle, "Pre-test runtime bundle");
                record["runtimeBundleVerifiedBefore"] = true;
            }

            Save(options.Output, ledger);
            var prefix = project.Name + "-" + kind + "-" + framework;
            var stdout = Path.Combine(options.Output, prefix + ".stdout.log");
            var stderr = Path.Combine(options.Output, prefix + ".stderr.log");
            stdoutPath = stdout;
            stderrPath = stderr;
            record["stdoutPath"] = stdout;
            record["stderrPath"] = stderr;
            record["processAttemptedUtc"] = Now();
            processStarted = Stopwatch.GetTimestamp();
            var result = await Execute(options, argv, stdout, stderr, kind == "build" ? options.BuildTimeout : options.TestTimeout).ConfigureAwait(false);
            record["exitCode"] = result.ExitCode;
            record["processId"] = result.ProcessId;
            record["elapsedSeconds"] = result.Seconds;
            record["timedOut"] = result.TimedOut;
            record["processCollectionFailure"] = result.Failure;
            record["stdout"] = LogGuard(stdout, result.Stdout);
            record["stderr"] = LogGuard(stderr, result.Stderr);
            var counts = ReadCounts(stdout, kind);
            record["counts"] = counts;
            Require(!result.TimedOut && result.Failure is null && result.Stdout.Complete && result.Stderr.Complete && !result.Stdout.Clipped && !result.Stderr.Clipped,
                "Process/log capture failed or exceeded its byte bound: " + prefix);
            Require(result.ExitCode == 0, "Actual child exit was nonzero: " + prefix);
            ValidateCounts(counts, kind, project.ExpectedCounts[framework]);
            record["exitAndCountsPassed"] = true;
        }
        catch (Exception exception)
        {
            record["failure"] = exception.ToString();
            stepFailure = exception;
        }
        finally
        {
            if (processStarted is { } timestamp && record["elapsedSeconds"] is null)
            {
                record["elapsedSeconds"] = Stopwatch.GetElapsedTime(timestamp).TotalSeconds;
            }

            try
            {
                foreach (var (name, path) in new[] { ("stdout", stdoutPath), ("stderr", stderrPath) })
                {
                    if (record[name] is null && path is not null && File.Exists(path))
                    {
                        var incomplete = Guard(path, HashFile(path));
                        incomplete["complete"] = false;
                        record[name] = incomplete;
                    }
                }
            }
            catch (Exception exception)
            {
                record["fallbackLogGuardFailure"] = exception.ToString();
                stepFailure ??= exception;
            }

            try
            {
                var after = CaptureInputs(options);
                record["inputSnapshotSha256After"] = Digest(after);
                VerifySnapshot(baseline, after, "Post-step source/configuration closure");
                VerifyExecutable(options, executable);
                record["inputsVerifiedAfter"] = true;
            }
            catch (Exception exception)
            {
                record["inputGuardFailure"] = exception.ToString();
                stepFailure ??= exception;
            }

            try
            {
                if (kind == "test" && Directory.Exists(bundleDirectory))
                {
                    var afterBundle = CaptureBundle(bundleDirectory);
                    record["runtimeBundleSha256After"] = Digest(afterBundle);
                    if (expectedBundle is not null)
                    {
                        VerifySnapshot(expectedBundle, afterBundle, "Runtime bundle changed during test");
                        record["runtimeBundleUnchangedAfterTest"] = true;
                    }
                }
                else if (kind == "test")
                {
                    var missingBundle = new InvalidOperationException("Actual runtime bundle disappeared during test.");
                    record["runtimeBundleGuardFailure"] = missingBundle.ToString();
                    stepFailure ??= missingBundle;
                }
            }
            catch (Exception exception)
            {
                record["runtimeBundleGuardFailure"] = exception.ToString();
                stepFailure ??= exception;
            }

            record["finishedUtc"] = Now();
            record["status"] = stepFailure is null ? "Passed" : "Failed";
            Save(options.Output, ledger);
            Emit(new JsonObject
            {
                ["kind"] = kind, ["framework"] = framework, ["status"] = record["status"]!.DeepClone(),
                ["project"] = project.Project,
                ["exitCode"] = record["exitCode"]?.DeepClone(), ["counts"] = record["counts"]?.DeepClone(),
            });
        }

        if (stepFailure is not null)
        {
            throw new InvalidOperationException("Matrix stopped at " + kind + " " + framework + ". See preserved step records.", stepFailure);
        }
    }

    private static async Task<Execution> Execute(Options options, string[] argv, string stdoutPath, string stderrPath, int seconds)
    {
        var start = new ProcessStartInfo(options.Dotnet)
        {
            WorkingDirectory = options.Root, UseShellExecute = false, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true,
        };
        foreach (var argument in argv)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = start };
        var started = Stopwatch.GetTimestamp();
        Require(process.Start(), "Unable to start explicit dotnet child.");
        var processId = process.Id;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        var stdoutCapture = new CaptureState();
        var stderrCapture = new CaptureState();
        var stdout = Pump(process.StandardOutput.BaseStream, stdoutPath, stdoutCapture, deadline.Token);
        var stderr = Pump(process.StandardError.BaseStream, stderrPath, stderrCapture, deadline.Token);
        string? failure = null;
        var timedOut = false;
        try
        {
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).WaitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            timedOut = exception is OperationCanceledException && deadline.IsCancellationRequested;
            failure = exception.ToString();
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (Exception cleanupError)
            {
                failure += "\nKill: " + cleanupError;
            }

            try
            {
                await deadline.CancelAsync().ConfigureAwait(false);
            }
            catch (Exception cleanupError)
            {
                failure += "\nCancellation cleanup: " + cleanupError;
            }
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(CleanupSeconds));
            try
            {
                await process.WaitForExitAsync(cleanup.Token).ConfigureAwait(false);
            }
            catch (Exception cleanupError)
            {
                failure += "\nExit cleanup: " + cleanupError;
            }

            foreach (var reader in new[] { process.StandardOutput, process.StandardError })
            {
                try
                {
                    reader.Dispose();
                }
                catch (Exception cleanupError)
                {
                    failure += "\nPipe disposal: " + cleanupError;
                }
            }
            try
            {
                await Task.WhenAll(stdout, stderr).WaitAsync(cleanup.Token).ConfigureAwait(false);
            }
            catch (Exception cleanupError)
            {
                failure += "\nPipe cleanup: " + cleanupError;
            }
        }

        return new(process.HasExited ? process.ExitCode : null, processId, Stopwatch.GetElapsedTime(started).TotalSeconds, timedOut, failure,
            stdoutCapture.Snapshot(stdout.IsCompletedSuccessfully),
            stderrCapture.Snapshot(stderr.IsCompletedSuccessfully));
    }

    private static async Task Pump(Stream input, string outputPath, CaptureState capture, CancellationToken cancellation)
    {
        await using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, BufferBytes, useAsync: true);
        var buffer = new byte[BufferBytes];
        while (true)
        {
            var count = await input.ReadAsync(buffer, cancellation).ConfigureAwait(false);
            if (count == 0)
            {
                await output.FlushAsync(cancellation).ConfigureAwait(false);
                capture.Complete = true;
                return;
            }

            capture.ObservedBytes += count;
            var keep = (int)Math.Min(count, MaximumLogBytes - capture.RetainedBytes);
            if (keep > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, keep), cancellation).ConfigureAwait(false);
                capture.RetainedBytes += keep;
            }
        }
    }

    private static JsonObject ReadCounts(string path, string kind)
    {
        var counts = new JsonObject();
        foreach (var line in File.ReadLines(path))
        {
            var text = line.Trim();
            if (kind == "build")
            {
                if (text == "Build succeeded.")
                {
                    counts["buildSucceeded"] = true;
                }

                SuffixCount(counts, text, " Warning(s)", "warnings");
                SuffixCount(counts, text, " Error(s)", "errors");
            }
            else
            {
                if (text.StartsWith("Test run summary: Passed! - ", StringComparison.Ordinal))
                {
                    counts["testPassed"] = true;
                }

                foreach (var name in new[] { "total", "failed", "succeeded", "skipped" })
                {
                    if (text.StartsWith(name + ":", StringComparison.Ordinal)
                        && int.TryParse(text.AsSpan(name.Length + 1).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var count))
                    {
                        Require(!counts.ContainsKey(name), "Ambiguous duplicate actual test count: " + name);
                        counts[name] = count;
                    }
                }
            }
        }

        return counts;
    }

    private static void SuffixCount(JsonObject counts, string text, string suffix, string name)
    {
        if (text.EndsWith(suffix, StringComparison.Ordinal)
            && int.TryParse(text.AsSpan(0, text.Length - suffix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var count))
        {
            counts[name] = count;
        }
    }

    private static void ValidateCounts(JsonObject counts, string kind, int expected)
    {
        if (kind == "build")
        {
            Require(counts["buildSucceeded"]?.GetValue<bool>() == true && counts["warnings"]?.GetValue<int>() == 0 && counts["errors"]?.GetValue<int>() == 0,
                "Strict build requires success footer and explicit zero warnings/errors.");
        }
        else
        {
            Require(counts["testPassed"]?.GetValue<bool>() == true && counts["total"]?.GetValue<int>() == expected && counts["succeeded"]?.GetValue<int>() == expected
                && counts["failed"]?.GetValue<int>() == 0 && counts["skipped"]?.GetValue<int>() == 0,
                "Test requires exact configured total/succeeded and zero failures/skips.");
        }
    }

    private static SortedDictionary<string, FileGuard> CaptureInputs(Options options)
    {
        var snapshot = NewSnapshot();
        foreach (var name in SourceDirectories)
        {
            var directory = Path.Combine(options.Root, name);
            if (Directory.Exists(directory))
            {
                Walk(directory, snapshot, ExcludedDirectories);
            }
        }

        foreach (var path in Directory.EnumerateFiles(options.Root))
        {
            if (ControlNames.Contains(Path.GetFileName(path)) || path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            {
                snapshot[path] = HashFile(path);
            }
        }

        for (var directory = new DirectoryInfo(options.Root).Parent; directory is not null; directory = directory.Parent)
        {
            foreach (var path in Directory.EnumerateFiles(directory.FullName))
            {
                if (ControlNames.Contains(Path.GetFileName(path)))
                {
                    snapshot[path] = HashFile(path);
                }
            }
        }

        foreach (var path in options.GuardFiles.Append(options.ConfigPath).Append(SelfPath()))
        {
            snapshot[path] = HashFile(path);
        }

        Require(snapshot.Count > 0, "No authored source/configuration closure captured.");
        return snapshot;
    }

    private static SortedDictionary<string, FileGuard> CaptureBundle(string directory)
    {
        Require(Directory.Exists(directory), "Actual runtime bundle missing: " + directory);
        var snapshot = NewSnapshot();
        Walk(directory, snapshot, new(StringComparer.OrdinalIgnoreCase) { "TestResults" });
        Require(snapshot.Count > 0, "Actual runtime bundle is empty.");
        return snapshot;
    }

    private static string BundleDirectory(Options options, ProjectOptions project, string framework) =>
        Path.Combine(options.Root, Path.GetDirectoryName(project.Project)!, "bin", "Release", framework);

    private static JsonObject ModuleIdentity(string path)
    {
        var guard = HashFile(path);
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        Require(pe.HasMetadata, "Actual test DLL lacks managed PE metadata: " + path);
        var metadata = pe.GetMetadataReader();
        var module = metadata.GetModuleDefinition();
        var result = Guard(path, guard);
        result["mvid"] = metadata.GetGuid(module.Mvid).ToString("D");
        result["moduleName"] = metadata.GetString(module.Name);
        result["peMachine"] = pe.PEHeaders.CoffHeader.Machine.ToString();
        result["corFlags"] = pe.PEHeaders.CorHeader?.Flags.ToString();
        if (metadata.IsAssembly)
        {
            var assembly = metadata.GetAssemblyDefinition();
            result["assemblyName"] = metadata.GetString(assembly.Name);
            result["assemblyVersion"] = assembly.Version.ToString();
        }

        Require(HashFile(path) == guard, "Module changed during metadata inspection: " + path);
        return result;
    }

    private static JsonObject ModuleMap(SortedDictionary<string, FileGuard> bundle)
    {
        var result = new JsonObject();
        foreach (var path in bundle.Keys.Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            if (pe.HasMetadata)
            {
                result[path] = ModuleIdentity(path);
            }
        }

        return result;
    }

    private static void Walk(string directory, SortedDictionary<string, FileGuard> snapshot, HashSet<string> excluded)
    {
        Require((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0, "Linked input directory requires independent review: " + directory);
        foreach (var path in Directory.EnumerateFiles(directory))
        {
            snapshot[path] = HashFile(path);
        }

        foreach (var path in Directory.EnumerateDirectories(directory))
        {
            if (!excluded.Contains(Path.GetFileName(path)))
            {
                Walk(path, snapshot, excluded);
            }
        }
    }

    private static FileGuard HashFile(string path)
    {
        var file = new FileInfo(path);
        Require(file.Exists && (file.Attributes & FileAttributes.ReparsePoint) == 0, "Missing/linked input file: " + path);
        var bytes = file.Length;
        var written = file.LastWriteTimeUtc;
        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        file.Refresh();
        Require(file.Exists && file.Length == bytes && file.LastWriteTimeUtc == written, "Input changed while hashing: " + path);
        return new(hash, bytes);
    }

    private static void VerifySnapshot(SortedDictionary<string, FileGuard> expected, SortedDictionary<string, FileGuard> actual, string context)
    {
        Require(expected.Count == actual.Count, context + ": file set/count changed.");
        foreach (var pair in expected)
        {
            Require(actual.TryGetValue(pair.Key, out var observed) && observed == pair.Value, context + ": " + pair.Key);
        }
    }

    private static void VerifyExecutable(Options options, FileGuard expected) => Require(HashFile(options.Dotnet) == expected, "Explicit dotnet executable changed.");

    private static SortedDictionary<string, FileGuard> NewSnapshot() => new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private static string Digest(SortedDictionary<string, FileGuard> snapshot)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var pair in snapshot)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(pair.Key + "\n" + pair.Value.Sha256 + "\n" + pair.Value.Bytes.ToString(CultureInfo.InvariantCulture) + "\n"));
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static JsonObject Guard(string path, FileGuard guard) => new() { ["path"] = path, ["sha256"] = guard.Sha256, ["bytes"] = guard.Bytes };

    private static JsonObject GuardMap(SortedDictionary<string, FileGuard> snapshot)
    {
        var result = new JsonObject();
        foreach (var pair in snapshot)
        {
            result[pair.Key] = Guard(pair.Key, pair.Value);
        }

        return result;
    }

    private static JsonObject LogGuard(string path, Capture capture)
    {
        var result = Guard(path, HashFile(path));
        result["observedBytes"] = capture.ObservedBytes;
        result["retainedBytes"] = capture.RetainedBytes;
        result["clipped"] = capture.Clipped;
        result["complete"] = capture.Complete;
        return result;
    }

    private static JsonArray Strings(IEnumerable<string> values)
    {
        var result = new JsonArray();
        foreach (var value in values)
        {
            result.Add((JsonNode)JsonValue.Create(value)!);
        }

        return result;
    }

    private static void Save(string directory, JsonObject ledger, bool overwrite = true) =>
        SaveJson(Path.Combine(directory, "matrix.json"), ledger, overwrite);

    private static void SaveJson(string path, JsonObject ledger, bool overwrite = true)
    {
        var temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                ledger.WriteTo(writer);
            }

            File.Move(temporary, path, overwrite);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private static void Emit(JsonObject value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            value.WriteTo(writer);
        }

        Console.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
    }

    private static Options ReadOptions(string[] args)
    {
        Require(args.Length == 2 && args[0] == "--config", "Usage: dotnet run --file runner.cs -- --config <absolute JSON path>");
        var configPath = Absolute(args[1]);
        var configGuard = HashFile(configPath);
        var configuration = JsonNode.Parse(File.ReadAllText(configPath)) as JsonObject ?? throw new InvalidOperationException("Configuration must be a JSON object.");
        Require(HashFile(configPath) == configGuard, "Configuration changed while parsing.");
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "root", "dotnet", "output", "projects", "buildTimeoutSeconds", "testTimeoutSeconds", "guardFiles" };
        Require(configuration.All(pair => allowed.Contains(pair.Key)), "Unknown configuration property.");
        var root = Absolute(Text(configuration, "root"));
        var dotnet = Absolute(Text(configuration, "dotnet"));
        var output = Absolute(Text(configuration, "output"));
        Require(Directory.Exists(root), "Actual source/project root must exist.");
        Require(File.Exists(dotnet), "Explicit dotnet executable must exist.");
        Require(!Path.Exists(output), "Output exists; select a new owned directory.");
        var relative = Path.GetRelativePath(root, output);
        Require(relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative), "Output must be outside the immutable source root.");
        Require(configuration["projects"] is JsonArray { Count: > 0 }, "Provide a nonempty projects array.");
        var projects = ((JsonArray)configuration["projects"]!).Select(node => ReadProject(root, node)).ToArray();
        Require(projects.Select(project => project.Project).Distinct(StringComparer.Ordinal).Count() == projects.Length, "Duplicate project.");
        var guards = configuration["guardFiles"] is JsonArray files
            ? files.Select(node => Absolute(node?.GetValue<string>() ?? throw new InvalidOperationException("Null guard file."))).ToArray()
            : [];
        return new(root, dotnet, output, configPath, projects,
            Integer(configuration, "buildTimeoutSeconds", 900, 7200), Integer(configuration, "testTimeoutSeconds", 900, 7200), guards, configuration, configGuard);
    }

    private static ProjectOptions ReadProject(string root, JsonNode? node)
    {
        var configuration = node as JsonObject ?? throw new InvalidOperationException("Each project must be an object.");
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "project", "frameworks", "expectedCounts" };
        Require(configuration.All(pair => allowed.Contains(pair.Key)), "Unknown project configuration property.");
        var project = Text(configuration, "project");
        Require(AllowedProjects.Contains(project) && File.Exists(Path.Combine(root, project)), "Unsupported or missing managed-provider project: " + project);
        var frameworks = configuration["frameworks"] is JsonArray requested
            ? requested.Select(value => value?.GetValue<string>() ?? throw new InvalidOperationException("Null framework.")).ToArray()
            : throw new InvalidOperationException("Each project requires explicit frameworks.");
        Require(frameworks.Length > 0 && frameworks.All(AllowedFrameworks.Contains) && frameworks.Distinct(StringComparer.Ordinal).Count() == frameworks.Length,
            "Select unique supported frameworks net8.0/net9.0/net10.0/net11.0.");
        Require(project != "tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj" || frameworks.All(framework => framework is "net10.0" or "net11.0"), "SDK tests support net10.0/net11.0 in this matrix.");
        var counts = configuration["expectedCounts"] as JsonObject ?? throw new InvalidOperationException("Each project requires explicit expectedCounts.");
        Require(counts.Count == frameworks.Length && counts.All(pair => frameworks.Contains(pair.Key, StringComparer.Ordinal)), "expectedCounts must match the requested framework set exactly.");
        var expected = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var framework in frameworks)
        {
            var count = counts[framework]?.GetValue<int>() ?? throw new InvalidOperationException("Missing expected count: " + framework);
            Require(count is >= 1 and <= 100_000, "Expected test count must be a positive bounded integer: " + framework);
            expected.Add(framework, count);
        }

        return new(project, Path.GetFileNameWithoutExtension(project), frameworks, expected);
    }

    private static string Absolute(string path)
    {
        Require(Path.IsPathFullyQualified(path), "Use an absolute path: " + path);
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static string Text(JsonObject configuration, string name) => configuration[name]?.GetValue<string>() ?? throw new InvalidOperationException("Missing configuration path: " + name);

    private static int Integer(JsonObject configuration, string name, int fallback, int maximum)
    {
        var value = configuration[name]?.GetValue<int>() ?? fallback;
        Require(value >= 1 && value <= maximum, "Invalid bounded integer: " + name);
        return value;
    }

    private static string SelfPath([CallerFilePath] string path = "") => Absolute(path);

    private static string Now() => TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private readonly record struct FileGuard(string Sha256, long Bytes);
    private readonly record struct Capture(long? ObservedBytes, long RetainedBytes, bool Clipped, bool Complete);
    private sealed class CaptureState
    {
        public long ObservedBytes { get; set; }
        public long RetainedBytes { get; set; }
        public bool Complete { get; set; }

        public Capture Snapshot(bool taskCompletedSuccessfully) =>
            new(ObservedBytes, RetainedBytes, ObservedBytes > RetainedBytes, taskCompletedSuccessfully && Complete);
    }
    private readonly record struct Execution(int? ExitCode, int ProcessId, double Seconds, bool TimedOut, string? Failure, Capture Stdout, Capture Stderr);
    private sealed record ProjectOptions(string Project, string Name, string[] Frameworks, Dictionary<string, int> ExpectedCounts);
    private sealed record Options(string Root, string Dotnet, string Output, string ConfigPath, ProjectOptions[] Projects, int BuildTimeout, int TestTimeout, string[] GuardFiles, JsonObject Configuration, FileGuard ParsedConfigGuard);
}
