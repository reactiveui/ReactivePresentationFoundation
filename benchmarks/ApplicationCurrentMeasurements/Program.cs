// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

namespace Rpf.Tools.ApplicationCurrentMeasurements;

/// <summary>Defines identical retained Current-read observations for separate old/new runtime processes.</summary>
internal static class Program
{
    /// <summary>The retained measured reference count.</summary>
    private const int ReadCount = 1_000_000;

    /// <summary>The same-helper warm reference count.</summary>
    private const int WarmReadCount = 1_000;

    /// <summary>Measures one genuine singleton construction and retained reads without resetting runtime state.</summary>
    /// <param name="args">A label, actual runtime source root and fresh JSON output path.</param>
    /// <returns>Zero after actual coherent observations and normal cleanup, otherwise one.</returns>
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3)
            {
                throw new ArgumentException("Supply LABEL RUNTIME_SOURCE_ROOT NEW_OUTPUT.json.", nameof(args));
            }

            var sourceRoot = Path.GetFullPath(args[1]);
            var sources = ReadSources(sourceRoot);
            var ownerThread = Environment.CurrentManagedThreadId;
            _ = GC.GetAllocatedBytesForCurrentThread();
            _ = Stopwatch.GetTimestamp();

            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var started = Stopwatch.GetTimestamp();
            var retained = new Application[ReadCount];
            var dispatcher = Dispatcher.CurrentDispatcher;
            var setup = Finish(allocated, started);

            allocated = GC.GetAllocatedBytesForCurrentThread();
            started = Stopwatch.GetTimestamp();
            var application = new Application();
            var construction = Finish(allocated, started);
            Interval activation;
            Interval warmup;
            Interval reads;
            int matches;
            try
            {
                allocated = GC.GetAllocatedBytesForCurrentThread();
                started = Stopwatch.GetTimestamp();
                PresentationRuntime.ActivateApplication(application);
                activation = Finish(allocated, started);

                allocated = GC.GetAllocatedBytesForCurrentThread();
                started = Stopwatch.GetTimestamp();
                var warmMatches = ReadAndRetain(application, retained, WarmReadCount);
                warmup = Finish(allocated, started);
                Require(warmMatches == WarmReadCount, "Warm Current references differ from the single constructed application.");

                allocated = GC.GetAllocatedBytesForCurrentThread();
                started = Stopwatch.GetTimestamp();
                matches = ReadAndRetain(application, retained, ReadCount);
                reads = Finish(allocated, started);
                Require(matches == ReadCount, "Measured Current references differ from the single constructed application.");
                Require(dispatcher == Dispatcher.CurrentDispatcher && ownerThread == Environment.CurrentManagedThreadId, "Observation left the application owner thread.");
                GC.KeepAlive(retained);
                GC.KeepAlive(application);
            }
            finally
            {
                application.Shutdown();
            }

            var after = ReadSources(sourceRoot);
            Require(sources.Count == after.Count, "Source input membership changed during observation.");
            foreach (var item in sources)
            {
                Require(after.TryGetValue(item.Key, out var hash) && hash == item.Value, "Source bytes changed during observation or cleanup.");
            }

            var identities = new JsonObject();
            foreach (var item in sources)
            {
                identities[item.Key] = item.Value;
            }

            var report = new JsonObject
            {
                ["definition"] = "application-current-v1-single-construction-explicit-activation-retained-reads",
                ["label"] = args[0],
                ["observedUtc"] = TimeProvider.System.GetUtcNow().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                ["runtime"] = RuntimeInformation.FrameworkDescription,
                ["os"] = RuntimeInformation.OSDescription,
                ["architecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["ownerThread"] = ownerThread,
                ["stopwatchFrequency"] = Stopwatch.Frequency,
                ["warmReadCount"] = WarmReadCount,
                ["readCount"] = ReadCount,
                ["matchingMeasuredReferences"] = matches,
                ["setupDispatcherAndRetentionArray"] = ToJson(setup),
                ["singleApplicationConstruction"] = ToJson(construction),
                ["explicitActivation"] = ToJson(activation),
                ["sameHelperWarmReads"] = ToJson(warmup),
                ["retainedCurrentReadsAndReferenceChecks"] = ToJson(reads),
                ["buildRpfSourceRoot"] = ReadMetadata("BuildRpfSourceRoot"),
                ["actualRuntimeSourceRoot"] = sourceRoot,
                ["sourceFingerprintsStable"] = true,
                ["sourceFingerprintScope"] = "Five listed runtime C# inputs and three authored measurement files; complete source/build closure supplied externally",
                ["sourceFingerprints"] = identities,
                ["modules"] = ReadModules(),
                ["scope"] = "Raw current-thread managed bytes and elapsed ticks. Setup, singleton construction, explicit activation, warm reads and retained reads are separate. Read interval includes loop, stores and reference checks; no native, WPF, throughput ranking or object-size claim.",
                ["limits"] = "A genuine singleton cannot be repeatedly constructed for warmup in one process. First construction includes cold type/JIT/registration effects after dispatcher setup. 1000 helper reads do not guarantee completed JIT tiering; measured reads may include tiering, scheduling and GC pauses. Process startup, provenance hashing, reporting and cleanup are outside intervals.",
            };
            using var output = new FileStream(Path.GetFullPath(args[2]), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
            report.WriteTo(writer);
            writer.Flush();
            GC.KeepAlive(retained);
            GC.KeepAlive(application);
            return 0;
        }
        catch (Exception exception)
        {
            using var error = Console.OpenStandardError();
            using var writer = new Utf8JsonWriter(error);
            new JsonObject { ["error"] = exception.ToString() }.WriteTo(writer);
            writer.Flush();
            return 1;
        }
    }

    /// <summary>Runs the identical warmed/measured helper without per-iteration reporting or delegates.</summary>
    /// <param name="application">The single genuine application.</param>
    /// <param name="retained">The array allocated in the separate setup interval.</param>
    /// <param name="count">The fixed warm or measured reference count.</param>
    /// <returns>The number of independently matching references.</returns>
    private static int ReadAndRetain(Application application, Application[] retained, int count)
    {
        var matches = 0;
        for (var index = 0; index < count; index++)
        {
            var current = Application.Current;
            retained[index] = current;
            matches += ReferenceEquals(current, application) ? 1 : 0;
        }

        return matches;
    }

    /// <summary>Closes an interval before any receipt objects are created.</summary>
    /// <param name="allocated">The original thread allocation counter.</param>
    /// <param name="started">The original monotonic timestamp.</param>
    /// <returns>The raw independent counters.</returns>
    private static Interval Finish(long allocated, long started)
    {
        var ticks = Stopwatch.GetTimestamp() - started;
        return new(GC.GetAllocatedBytesForCurrentThread() - allocated, ticks);
    }

    /// <summary>Formats an already completed observation outside every measured interval.</summary>
    /// <param name="interval">The immutable raw values.</param>
    /// <returns>The independently recorded JSON row.</returns>
    private static JsonObject ToJson(Interval interval) => new()
    {
        ["currentThreadManagedBytes"] = interval.CurrentThreadManagedBytes,
        ["elapsedStopwatchTicks"] = interval.ElapsedStopwatchTicks,
    };

    /// <summary>Reads selected actual runtime and measurement source bytes independently of loaded binary identities.</summary>
    /// <param name="runtimeRoot">The explicitly supplied runtime source root.</param>
    /// <returns>The ordered exact source fingerprints.</returns>
    private static SortedDictionary<string, string> ReadSources(string runtimeRoot)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var relative in new[]
        {
            "src/RPF.PresentationFramework/Application.cs", "src/RPF.PresentationFramework/PresentationRuntime.cs",
            "src/RPF.PresentationFramework/ResourceDictionary.cs", "src/RPF.PresentationFramework/WindowCollection.cs", "src/RPF.WindowsBase/Dispatcher.cs",
        })
        {
            var path = Path.Combine(runtimeRoot, relative);
            result.Add(path, HashFile(path));
        }

        var measurementRoot = ReadMetadata("MeasurementSourceRoot");
        foreach (var name in new[] { "ApplicationCurrentMeasurements.csproj", "Program.cs", "README.md" })
        {
            var path = Path.Combine(measurementRoot, name);
            result.Add(path, HashFile(path));
        }

        return result;
    }

    /// <summary>Captures identities of actual loaded first-party runtime and measurement modules.</summary>
    /// <returns>The actual loaded module evidence, separately from source hashes.</returns>
    private static JsonArray ReadModules()
    {
        var result = new JsonArray();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name;
            if (string.IsNullOrEmpty(assembly.Location) || !(name is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml" or "ApplicationCurrentMeasurements" ||
                (name?.StartsWith("RPF.", StringComparison.Ordinal) ?? false)))
            {
                continue;
            }

            result.Add((JsonNode)new JsonObject
            {
                ["fullName"] = assembly.FullName,
                ["moduleVersionId"] = assembly.ManifestModule.ModuleVersionId.ToString(),
                ["path"] = assembly.Location,
                ["sha256"] = HashFile(assembly.Location),
            });
        }

        return result;
    }

    /// <summary>Reads explicit compilation metadata without inferring the runtime bundle's source.</summary>
    /// <param name="metadataName">The required metadata key.</param>
    /// <returns>The exact build-supplied metadata value.</returns>
    private static string ReadMetadata(string metadataName)
    {
        foreach (var item in typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (item.Key == metadataName)
            {
                return item.Value ?? throw new InvalidOperationException("Empty required compilation metadata.");
            }
        }

        throw new InvalidOperationException("Missing required compilation metadata.");
    }

    /// <summary>Hashes actual source or deployed module bytes outside all measurement intervals.</summary>
    /// <param name="path">The actual existing file.</param>
    /// <returns>The lowercase SHA-256.</returns>
    private static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    /// <summary>Rejects an incoherent actual public observation.</summary>
    /// <param name="condition">The real observed condition.</param>
    /// <param name="message">The concrete failed observation.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Stores raw counters before reporting allocates any receipt values.</summary>
    /// <param name="CurrentThreadManagedBytes">The actual current-thread byte delta.</param>
    /// <param name="ElapsedStopwatchTicks">The actual monotonic tick delta.</param>
    private readonly record struct Interval(long CurrentThreadManagedBytes, long ElapsedStopwatchTicks);
}
