// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Rpf.Tools.ApplicationCurrentPreparation;

/// <summary>Prepares fresh old/new bundles without executing either benchmark or changing runtime dependencies.</summary>
internal static class Program
{
    /// <summary>The explicitly reviewed baseline source commit.</summary>
    private const string BaselineCommit = "18904e5";

    /// <summary>The selected unchanged benchmark source identity scope.</summary>
    private static readonly string[] SelectedSources =
    [
        "src/RPF.PresentationFramework/Application.cs", "src/RPF.PresentationFramework/PresentationRuntime.cs",
        "src/RPF.PresentationFramework/ResourceDictionary.cs", "src/RPF.PresentationFramework/WindowCollection.cs", "src/RPF.WindowsBase/Dispatcher.cs",
    ];

    /// <summary>The three identical measurement files to append to the old runtime without replacing dependencies.</summary>
    private static readonly string[] MeasurementFiles =
        ["ApplicationCurrentMeasurements.dll", "ApplicationCurrentMeasurements.deps.json", "ApplicationCurrentMeasurements.runtimeconfig.json"];

    /// <summary>Validates all inputs before preparing exclusive output and records only actual source/file evidence.</summary>
    /// <param name="args">Repository, baseline runtime, candidate output, candidate source and fresh output roots.</param>
    /// <returns>Zero only after verified immutable input copies, otherwise one.</returns>
    private static async Task<int> Main(string[] args)
    {
        try
        {
            Require(args.Length == 5, "Supply REPOSITORY_ROOT BASELINE_RUNTIME_ROOT CANDIDATE_BENCHMARK_OUTPUT CANDIDATE_SOURCE_ROOT FRESH_OUTPUT_ROOT.");
            var repository = Path.GetFullPath(args[0]);
            var baselineRoot = Path.GetFullPath(args[1]);
            var candidateRoot = Path.GetFullPath(args[2]);
            var candidateSourceRoot = Path.GetFullPath(args[3]);
            var destination = Path.GetFullPath(args[4]);
            Require(!Directory.Exists(destination) && !File.Exists(destination), "Output root must be fresh.");
            Require(!IsWithin(destination, baselineRoot) && !IsWithin(destination, candidateRoot) && !IsWithin(destination, candidateSourceRoot), "Output must be outside the baseline, candidate output and candidate source inputs.");
            var receiptPath = Path.Combine(baselineRoot, "composition-receipt.json");
            var receiptHash = HashFile(receiptPath);
            var receipt = JsonNode.Parse(File.ReadAllBytes(receiptPath)) ?? throw new InvalidOperationException("No composition receipt.");
            var expectedBaseline = new SortedDictionary<string, Identity>(StringComparer.Ordinal);
            foreach (var item in receipt["actualRuntimeFiles"]!.AsArray())
            {
                var path = item!["path"]!.GetValue<string>();
                var relative = Path.GetRelativePath(baselineRoot, path);
                Require(!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Receipt file is outside the selected baseline runtime.");
                expectedBaseline.Add(relative, ReadReceiptIdentity(item!));
            }

            Require(expectedBaseline.Count == receipt["runtimeFileCount"]!.GetValue<int>(), "Receipt runtime count disagrees with its actual inventory.");
            var baseline = Snapshot(baselineRoot, excludeCompositionReceipt: true);
            RequireSame(expectedBaseline, baseline, "Baseline runtime bytes/inventory differ from the frozen composition receipt.");
            var oldSources = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            var newSources = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var relative in SelectedSources)
            {
                Identity? expected = null;
                foreach (var item in receipt["sourceInputs"]!.AsArray())
                {
                    if (item!["path"]!.GetValue<string>().Replace('\\', '/').EndsWith("/" + relative, StringComparison.Ordinal))
                    {
                        Require(expected is null, "Ambiguous selected baseline source identity.");
                        expected = ReadReceiptIdentity(item!);
                    }
                }

                var bytes = await ReadCommittedSource(repository, relative).ConfigureAwait(false);
                Require(expected is not null && Identify(bytes) == expected.Value, "Committed baseline source does not match the frozen receipt: " + relative);
                oldSources.Add(relative, bytes);
                newSources.Add(relative, File.ReadAllBytes(Path.Combine(candidateSourceRoot, relative)));
            }

            var candidate = Snapshot(candidateRoot, excludeCompositionReceipt: false);
            foreach (var name in MeasurementFiles)
            {
                Require(candidate.ContainsKey(name), "Candidate output omits a required benchmark file: " + name);
                Require(!baseline.ContainsKey(name), "Appending benchmark files would replace a tested baseline input: " + name);
            }

            using var reservation = new FileStream(destination + ".reservation", FileMode.CreateNew, FileAccess.Write, FileShare.None);
            _ = Directory.CreateDirectory(destination);
            var oldRuntime = Path.Combine(destination, "old-runtime");
            var newRuntime = Path.Combine(destination, "new-runtime");
            CopySnapshot(baselineRoot, oldRuntime, baseline);
            CopySnapshot(candidateRoot, newRuntime, candidate);
            foreach (var name in MeasurementFiles)
            {
                File.Copy(Path.Combine(candidateRoot, name), Path.Combine(oldRuntime, name), overwrite: false);
            }

            FreezeSources(Path.Combine(destination, "old-selected-source"), oldSources);
            FreezeSources(Path.Combine(destination, "new-selected-source"), newSources);
            RequireSame(baseline, Snapshot(baselineRoot, excludeCompositionReceipt: true), "Baseline runtime changed during preparation.");
            RequireSame(candidate, Snapshot(candidateRoot, excludeCompositionReceipt: false), "Candidate output changed during preparation.");
            foreach (var item in newSources)
            {
                Require(Identify(File.ReadAllBytes(Path.Combine(candidateSourceRoot, item.Key))) == Identify(item.Value), "Candidate source changed during preparation.");
            }

            Require(HashFile(receiptPath) == receiptHash, "Composition receipt changed during preparation.");
            var preparedOld = new SortedDictionary<string, Identity>(baseline, StringComparer.Ordinal);
            foreach (var name in MeasurementFiles)
            {
                preparedOld.Add(name, candidate[name]);
            }

            RequireSame(preparedOld, Snapshot(oldRuntime, excludeCompositionReceipt: false), "Prepared old bundle differs from verified inputs plus identical benchmark files.");
            RequireSame(candidate, Snapshot(newRuntime, excludeCompositionReceipt: false), "Prepared new bundle differs from actual candidate output.");
            var report = new JsonObject
            {
                ["status"] = "prepared; benchmark not executed by this helper",
                ["preparedUtc"] = TimeProvider.System.GetUtcNow().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                ["compositionReceiptPath"] = receiptPath,
                ["compositionReceiptSha256"] = receiptHash,
                ["baselineCommit"] = BaselineCommit,
                ["baselineRuntimeRoot"] = baselineRoot,
                ["baselineRuntimeFileCount"] = baseline.Count,
                ["baselineRuntimeInputs"] = ToJson(baseline),
                ["candidateRuntimeRoot"] = candidateRoot,
                ["candidateRuntimeInputs"] = ToJson(candidate),
                ["candidateSelectedSourceRoot"] = candidateSourceRoot,
                ["baselineSelectedSourceInputs"] = SourceJson(oldSources),
                ["candidateSelectedSourceInputs"] = SourceJson(newSources),
                ["preparedOldRuntime"] = oldRuntime,
                ["preparedNewRuntime"] = newRuntime,
                ["preparedOldSelectedSourceRoot"] = Path.Combine(destination, "old-selected-source"),
                ["preparedNewSelectedSourceRoot"] = Path.Combine(destination, "new-selected-source"),
                ["identicalMeasurementFiles"] = new JsonArray(MeasurementFiles[0], MeasurementFiles[1], MeasurementFiles[2]),
                ["inputsStableDuringPreparation"] = true,
                ["scope"] = "Exact file/source freezing only. Benchmark metadata bytes are unchanged. Root supplies complete source/build provenance and executes fresh processes; no source/binary, native, WPF, MSRV or performance claim.",
            };
            using var output = new FileStream(Path.Combine(destination, "preparation-receipt.json"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
            report.WriteTo(writer);
            writer.Flush();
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

    /// <summary>Reads exact committed source bytes using one bounded read-only Git command.</summary>
    /// <param name="repository">The existing repository root.</param>
    /// <param name="relative">The fixed selected source path.</param>
    /// <returns>The actual bytes returned by the specified commit.</returns>
    private static async Task<byte[]> ReadCommittedSource(string repository, string relative)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = repository, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("show");
        start.ArgumentList.Add(BaselineCommit + ":" + relative);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start read-only Git source capture.");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var bytes = new MemoryStream();
        var error = process.StandardError.ReadToEndAsync(deadline.Token);
        try
        {
            await process.StandardOutput.BaseStream.CopyToAsync(bytes, deadline.Token).ConfigureAwait(false);
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            var errorText = await error.ConfigureAwait(false);
            Require(process.ExitCode == 0, "Read-only Git source capture failed: " + errorText);
            return bytes.ToArray();
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    /// <summary>Captures every actual file identity under a runtime root.</summary>
    /// <param name="root">The actual runtime directory.</param>
    /// <param name="excludeCompositionReceipt">Whether its separate provenance receipt is excluded.</param>
    /// <returns>The sorted complete actual file inventory.</returns>
    private static SortedDictionary<string, Identity> Snapshot(string root, bool excludeCompositionReceipt)
    {
        var result = new SortedDictionary<string, Identity>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path);
            if (excludeCompositionReceipt && relative == "composition-receipt.json")
            {
                continue;
            }

            result.Add(relative, new(new FileInfo(path).Length, HashFile(path)));
        }

        return result;
    }

    /// <summary>Copies to a fresh destination without replacing any tested file.</summary>
    /// <param name="source">The actual source runtime root.</param>
    /// <param name="destination">The fresh prepared bundle root.</param>
    /// <param name="files">The verified actual source inventory.</param>
    private static void CopySnapshot(string source, string destination, SortedDictionary<string, Identity> files)
    {
        _ = Directory.CreateDirectory(destination);
        foreach (var item in files)
        {
            var target = Path.Combine(destination, item.Key);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(source, item.Key), target, overwrite: false);
        }
    }

    /// <summary>Freezes selected actual source bytes under their ordinary repository-relative paths.</summary>
    /// <param name="root">The fresh source snapshot root.</param>
    /// <param name="sources">The captured exact source bytes.</param>
    private static void FreezeSources(string root, SortedDictionary<string, byte[]> sources)
    {
        foreach (var item in sources)
        {
            var target = Path.Combine(root, item.Key);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            output.Write(item.Value);
        }

        RequireSame(SourceIdentities(sources), Snapshot(root, excludeCompositionReceipt: false), "Frozen selected source bytes differ from their verified inputs.");
    }

    /// <summary>Checks complete inventory and byte identities.</summary>
    /// <param name="expected">The independently frozen expected identities.</param>
    /// <param name="actual">The actual current identities.</param>
    /// <param name="message">The concrete guard failure.</param>
    private static void RequireSame(SortedDictionary<string, Identity> expected, SortedDictionary<string, Identity> actual, string message)
    {
        Require(expected.Count == actual.Count, message);
        foreach (var item in expected)
        {
            Require(actual.TryGetValue(item.Key, out var identity) && identity == item.Value, message);
        }
    }

    /// <summary>Captures exact selected source identities.</summary>
    /// <param name="sources">The captured actual bytes.</param>
    /// <returns>The exact sorted source hashes and lengths.</returns>
    private static SortedDictionary<string, Identity> SourceIdentities(SortedDictionary<string, byte[]> sources)
    {
        var result = new SortedDictionary<string, Identity>(StringComparer.Ordinal);
        foreach (var item in sources)
        {
            result.Add(item.Key, Identify(item.Value));
        }

        return result;
    }

    /// <summary>Formats already captured source identities.</summary>
    /// <param name="sources">The captured actual source bytes.</param>
    /// <returns>The exact source evidence.</returns>
    private static JsonObject SourceJson(SortedDictionary<string, byte[]> sources) => ToJson(SourceIdentities(sources));

    /// <summary>Formats captured file identities without executing their contents.</summary>
    /// <param name="files">The actual file identities.</param>
    /// <returns>The receipt inventory.</returns>
    private static JsonObject ToJson(SortedDictionary<string, Identity> files)
    {
        var result = new JsonObject();
        foreach (var item in files)
        {
            result[item.Key] = new JsonObject { ["bytes"] = item.Value.Bytes, ["sha256"] = item.Value.Sha256 };
        }

        return result;
    }

    /// <summary>Reads one frozen receipt identity.</summary>
    /// <param name="item">The original receipt item.</param>
    /// <returns>The exact independently recorded size and hash.</returns>
    private static Identity ReadReceiptIdentity(JsonNode item) => new(item["bytes"]!.GetValue<long>(), item["sha256"]!.GetValue<string>());

    /// <summary>Identifies captured exact bytes.</summary>
    /// <param name="bytes">The original bytes.</param>
    /// <returns>The exact length and SHA-256.</returns>
    private static Identity Identify(byte[] bytes) => new(bytes.LongLength, Convert.ToHexStringLower(SHA256.HashData(bytes)));

    /// <summary>Hashes one actual file without executing it.</summary>
    /// <param name="path">The actual file path.</param>
    /// <returns>The exact lowercase SHA-256.</returns>
    private static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    /// <summary>Protects input roots against an accidentally nested preparation destination.</summary>
    /// <param name="path">The requested fresh destination.</param>
    /// <param name="root">An input directory that must remain unchanged.</param>
    /// <returns>Whether the destination is at or below this input.</returns>
    private static bool IsWithin(string path, string root)
    {
        var relative = Path.GetRelativePath(root, path);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    /// <summary>Rejects an unmet source/file preparation guard.</summary>
    /// <param name="condition">The actual checked condition.</param>
    /// <param name="message">The concrete guard failure.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Retains actual size and byte identity separately from runtime source claims.</summary>
    /// <param name="Bytes">The actual file length.</param>
    /// <param name="Sha256">The exact SHA-256.</param>
    private readonly record struct Identity(long Bytes, string Sha256);
}
