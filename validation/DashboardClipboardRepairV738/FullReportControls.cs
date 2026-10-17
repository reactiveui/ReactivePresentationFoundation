// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:property TargetFramework=net10.0
#:property Nullable=enable
#:property TreatWarningsAsErrors=true
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace DashboardClipboardRepairV738;

/// <summary>Runs isolated adversarial copies through an already built coverage gate.</summary>
internal static class Controls
{
    /// <summary>Identifies physical line coverage entries.</summary>
    private const string LineEntryPrefix = "DA:";

    /// <summary>Defines the ArgumentCount value.</summary>
    private const int ArgumentCount = 5;

    /// <summary>Defines the GateArgument value.</summary>
    private const int GateArgument = 2;

    /// <summary>Defines the OutputArgument value.</summary>
    private const int OutputArgument = 3;

    /// <summary>Defines the ControlCount value.</summary>
    private const int ControlCount = 9;

    /// <summary>Defines the DigestLength value.</summary>
    private const int DigestLength = 64;

    /// <summary>Defines the MergedRunCount value.</summary>
    private const int MergedRunCount = 2;

    /// <summary>Defines the SegmentHitIndex value.</summary>
    private const int SegmentHitIndex = 2;

    /// <summary>Defines the BranchTrueIndex value.</summary>
    private const int BranchTrueIndex = 4;

    /// <summary>Defines the BranchFalseIndex value.</summary>
    private const int BranchFalseIndex = 5;

    /// <summary>Defines the BranchFileIndex value.</summary>
    private const int BranchFileIndex = 6;

    /// <summary>Defines the RegionHitIndex value.</summary>
    private const int RegionHitIndex = 4;

    /// <summary>Defines the FilesKey value.</summary>
    private const string FilesKey = "files";

    /// <summary>Defines the SummaryKey value.</summary>
    private const string SummaryKey = "summary";

    /// <summary>Defines the CountKey value.</summary>
    private const string CountKey = "count";

    /// <summary>Defines the BranchesKey value.</summary>
    private const string BranchesKey = "branches";

    /// <summary>Defines the CoveredKey value.</summary>
    private const string CoveredKey = "covered";

    /// <summary>Defines the TotalsKey value.</summary>
    private const string TotalsKey = "totals";

    /// <summary>Defines the ReportTotalsKey value.</summary>
    private const string ReportTotalsKey = "reportTotals";

    /// <summary>Defines the DataKey value.</summary>
    private const string DataKey = "data";

    /// <summary>Defines the FunctionsKey value.</summary>
    private const string FunctionsKey = "functions";

    /// <summary>Defines the LinesKey value.</summary>
    private const string LinesKey = "lines";

    /// <summary>Defines the FilenameKey value.</summary>
    private const string FilenameKey = "filename";

    /// <summary>Defines the LcovPathKey value.</summary>
    private const string LcovPathKey = "lcovPath";

    /// <summary>Defines the JsonPathKey value.</summary>
    private const string JsonPathKey = "jsonPath";

    /// <summary>Identifies the DuplicateBranchControl mutation.</summary>
    private const int DuplicateBranchControl = 2;

    /// <summary>Identifies the TruncatedControl mutation.</summary>
    private const int TruncatedControl = 3;

    /// <summary>Identifies the HitControl mutation.</summary>
    private const int HitControl = 4;

    /// <summary>Identifies the SummaryControl mutation.</summary>
    private const int SummaryControl = 5;

    /// <summary>Identifies the ContextControl mutation.</summary>
    private const int ContextControl = 6;

    /// <summary>Identifies the MergedControl mutation.</summary>
    private const int MergedControl = 7;

    /// <summary>Writes control progress through the output abstraction.</summary>
    private static readonly TextWriter Progress = Console.Out;

    /// <summary>Executes one selected mutation without rebuilding or collecting coverage.</summary>
    /// <param name="args">Source root, receipt, built gate, new output directory, and zero-based control index.</param>
    /// <returns>A task yielding zero when every rejection and input immutability check succeeds.</returns>
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != ArgumentCount)
        {
            throw new ArgumentException("SOURCE_ROOT RECEIPT BUILT_GATE NEW_OUTPUT_DIRECTORY ZERO_BASED_CONTROL_INDEX");
        }

        int control = int.Parse(args[ArgumentCount - 1], CultureInfo.InvariantCulture);
        if (control < 0 || control >= ControlCount)
        {
            throw new ArgumentOutOfRangeException(nameof(args), "Control index must be between 0 and 8");
        }

        string root = Path.GetFullPath(args[0]);
        string receiptPath = Path.GetFullPath(args[1]);
        var original = JsonNode.Parse(await File.ReadAllTextAsync(receiptPath))!.AsObject();
        string lcov = await File.ReadAllTextAsync(original[LcovPathKey]!.GetValue<string>());
        string json = await File.ReadAllTextAsync(original[JsonPathKey]!.GetValue<string>());
        var originals = Snapshot(root, receiptPath, original);
        string output = Path.GetFullPath(args[OutputArgument]);
        if (Directory.Exists(output))
        {
            throw new IOException("Output directory must not already exist");
        }

        _ = Directory.CreateDirectory(output);
        Create(Path.Combine(output, "immutable-before.json"), JsonSerializer.Serialize(originals));
        try
        {
            Verify(originals);
            await RunControl(control, root, original, lcov, json, args[GateArgument], output);
            Verify(originals);
        }
        finally
        {
            Verify(originals);
            Create(Path.Combine(output, "immutable-after.json"), JsonSerializer.Serialize(Snapshot(root, receiptPath, original)));
        }

        return 0;
    }

    /// <summary>Captures every immutable original digest.</summary>
    /// <param name="root">Source root.</param>
    /// <param name="receiptPath">Original receipt path.</param>
    /// <param name="receipt">Original receipt.</param>
    /// <returns>Original paths and digests.</returns>
    private static Dictionary<string, string> Snapshot(string root, string receiptPath, JsonObject receipt)
    {
        var result = new Dictionary<string, string> { [receiptPath] = Hash(receiptPath) };
        foreach (string key in new[] { LcovPathKey, JsonPathKey })
        {
            string path = receipt[key]!.GetValue<string>();
            result.Add(path, Hash(path));
        }

        foreach (var pin in receipt["sourceSha256"]!.AsObject())
        {
            string path = Path.Combine(root, pin.Key);
            result.Add(path, Hash(path));
        }

        return result;
    }

    /// <summary>Writes and runs one isolated mutation.</summary>
    /// <param name="control">Zero-based mutation index.</param>
    /// <param name="root">Source root.</param>
    /// <param name="original">Original receipt.</param>
    /// <param name="lcov">Original LCOV.</param>
    /// <param name="json">Original JSON.</param>
    /// <param name="gate">Built gate.</param>
    /// <param name="output">New output directory.</param>
    /// <returns>A task completing after the isolated rejection is verified.</returns>
    private static async Task RunControl(int control, string root, JsonObject original, string lcov, string json, string gate, string output)
    {
        string prefix = Path.Combine(output, $"control-{control + 1:D2}");
        string expected = PrepareControl(control, root, original, lcov, json, prefix);
        // Preparation has returned, so its report DOM and serialization buffers are unreachable.
        // Reclaim them before starting the separately allocated gate process.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        string lp = $"{prefix}.lcov";
        string jp = $"{prefix}.json";
        string rp = $"{prefix}.receipt.json";
        var result = await InvokeGate(gate, [root, lp, jp, rp]);
        Create($"{prefix}.log", result.Log);
        if (result.ExitCode == 0 || !result.Log.Contains($"HOLD: {expected}", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Control {control + 1}: expected {expected}; see {prefix}.log");
        }

        await Progress.WriteLineAsync($"PASS control {control + 1}: {expected}");
    }

    /// <summary>Writes the isolated mutation before releasing its report DOM.</summary>
    /// <param name="control">Zero-based mutation index.</param>
    /// <param name="root">Source root.</param>
    /// <param name="original">Original receipt.</param>
    /// <param name="lcov">Original LCOV.</param>
    /// <param name="json">Original JSON.</param>
    /// <param name="prefix">New artifact path prefix.</param>
    /// <returns>The unchanged expected gate rejection.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string PrepareControl(int control, string root, JsonObject original, string lcov, string json, string prefix)
    {
        var receipt = original.DeepClone().AsObject();
        var report = JsonNode.Parse(json)!;
        var mutation = Mutate(control, root, lcov, report, receipt);
        string lp = $"{prefix}.lcov";
        string jp = $"{prefix}.json";
        string rp = $"{prefix}.receipt.json";
        Create(lp, mutation.Text);
        using (var stream = new FileStream(jp, FileMode.CreateNew, FileAccess.Write))
        using (var writer = new Utf8JsonWriter(stream))
        {
            report.WriteTo(writer);
        }
        receipt[LcovPathKey] = lp;
        receipt[JsonPathKey] = jp;
        receipt["lcovSha256"] = control == 0 ? new string('0', DigestLength) : Hash(lp);
        receipt["jsonSha256"] = Hash(jp);
        Create(rp, receipt.ToJsonString());
        return mutation.Expected;
    }

    /// <summary>Invokes the built gate and captures both output streams.</summary>
    /// <param name="gate">Gate executable or DLL.</param>
    /// <param name="arguments">Gate arguments.</param>
    /// <returns>A task yielding the exit code and combined output.</returns>
    private static async Task<(int ExitCode, string Log)> InvokeGate(string gate, string[] arguments)
    {
        bool dll = gate.EndsWith(".dll", StringComparison.Ordinal);
        var start = new ProcessStartInfo { FileName = dll ? "dotnet" : gate, RedirectStandardOutput = true, RedirectStandardError = true };
        if (dll)
        {
            start.ArgumentList.Add(Path.GetFullPath(gate));
        }

        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new IOException("Gate process failed to start");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, $"{await stdout}{await stderr}");
    }

    /// <summary>Applies the selected mutation to copied artifacts.</summary>
    /// <param name="control">Zero-based mutation index.</param>
    /// <param name="root">Source root.</param>
    /// <param name="text">Original LCOV.</param>
    /// <param name="report">Copied JSON.</param>
    /// <param name="receipt">Copied receipt.</param>
    /// <returns>Mutated LCOV and expected rejection.</returns>
    private static (string Text, string Expected) Mutate(int control, string root, string text, JsonNode report, JsonObject receipt)
    {
        return control switch
        {
            0 => (text, "SHA256 mismatch:"),
            1 => (Duplicate(text, LineEntryPrefix), "duplicate/invalid DA"),
            DuplicateBranchControl => (Duplicate(text, "BRDA:"), "duplicate/invalid BRDA"),
            TruncatedControl => (text[..text.LastIndexOf("end_of_record", StringComparison.Ordinal)], "truncated/empty LCOV"),
            HitControl => (ChangeHit(text), "JSON/LCOV DA mismatch:"),
            SummaryControl => (ChangeSummary(text, report), "JSON/LCOV totals mismatch:"),
            ContextControl => (RemoveContext(text, report, receipt, Path.Combine(root, "native/rpf-window/src/clipboard.rs")), "full context/dependency report required"),
            MergedControl => (ChangeMerged(text, receipt), "merged/filtered report"),
            _ => (ZeroCoverage(text, report, receipt), "aggregate product coverage below 98%"),
        };
    }

    /// <summary>Changes one copied JSON summary denominator.</summary>
    /// <param name="text">LCOV to retain.</param>
    /// <param name="report">Copied JSON report.</param>
    /// <returns>Unchanged LCOV.</returns>
    private static string ChangeSummary(string text, JsonNode report)
    {
        var summary = report[DataKey]![0]![FilesKey]![0]![SummaryKey]![LinesKey]!;
        summary[CountKey] = summary[CountKey]!.GetValue<long>() + 1;
        return text;
    }

    /// <summary>Marks the copied receipt as merged.</summary>
    /// <param name="text">LCOV to retain.</param>
    /// <param name="receipt">Copied receipt.</param>
    /// <returns>Unchanged LCOV.</returns>
    private static string ChangeMerged(string text, JsonObject receipt)
    {
        receipt["mergedRuns"] = MergedRunCount;
        return text;
    }

    /// <summary>Hashes an existing immutable input.</summary>
    /// <param name="path">Input filename.</param>
    /// <returns>Lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    /// <summary>Checks all retained source and report inputs.</summary>
    /// <param name="originals">Original path and digest pairs.</param>
    private static void Verify(Dictionary<string, string> originals)
    {
        foreach (var pair in originals)
        {
            if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Hash(pair.Key)), Convert.FromHexString(pair.Value)))
            {
                throw new InvalidDataException($"Original changed: {pair.Key}");
            }
        }
    }

    /// <summary>Writes a new artifact with exclusive creation.</summary>
    /// <param name="path">New filename.</param>
    /// <param name="text">Artifact content.</param>
    private static void Create(string path, string text)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        stream.Write(Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Duplicates the first matching physical LCOV entry.</summary>
    /// <param name="text">Original LCOV.</param>
    /// <param name="prefix">Entry prefix.</param>
    /// <returns>LCOV with one exact duplicate.</returns>
    private static string Duplicate(string text, string prefix)
    {
        int start = text.IndexOf($"\n{prefix}", StringComparison.Ordinal) + 1;
        if (start == 0)
        {
            throw new InvalidDataException(prefix);
        }

        int end = text.IndexOf('\n', start);
        return text.Insert(end + 1, text[start..(end + 1)]);
    }

    /// <summary>Changes a positive hit count while preserving covered totals.</summary>
    /// <param name="text">Original LCOV.</param>
    /// <returns>LCOV with one inconsistent positive physical hit.</returns>
    private static string ChangeHit(string text)
    {
        string[] lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            if (!lines[index].StartsWith(LineEntryPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            string[] pair = lines[index].Split(',');
            long hits = long.Parse(pair[1], CultureInfo.InvariantCulture);
            if (hits <= 0)
            {
                continue;
            }

            lines[index] = $"{pair[0]},{(hits + 1).ToString(CultureInfo.InvariantCulture)}";
            return string.Join('\n', lines);
        }

        throw new InvalidDataException("No positive DA entry");
    }

    /// <summary>Removes one context record consistently from both formats and their inventory pins.</summary>
    /// <param name="text">Original LCOV.</param>
    /// <param name="report">Mutable LLVM export.</param>
    /// <param name="receipt">Mutable copied receipt.</param>
    /// <param name="path">Context source to remove.</param>
    /// <returns>LCOV retaining every other complete record.</returns>
    private static string RemoveContext(string text, JsonNode report, JsonObject receipt, string path)
    {
        var data = report[DataKey]![0]!;
        var files = data[FilesKey]!.AsArray();
        var removed = FindFile(files, path);
        foreach (string dimension in new[] { LinesKey, BranchesKey })
        {
            foreach (string key in new[] { CountKey, CoveredKey })
            {
                long decrement = removed[SummaryKey]![dimension]![key]!.GetValue<long>();
                data[TotalsKey]![dimension]![key] = data[TotalsKey]![dimension]![key]!.GetValue<long>() - decrement;
                receipt[ReportTotalsKey]![dimension]![key] = receipt[ReportTotalsKey]![dimension]![key]!.GetValue<long>() - decrement;
            }
        }

        _ = files.Remove(removed);
        foreach (var function in data[FunctionsKey]!.AsArray())
        {
            var names = function!["filenames"]!.AsArray();
            var branches = function[BranchesKey]!.AsArray();
            for (int index = branches.Count - 1; index >= 0; index--)
            {
                int fileId = branches[index]![BranchFileIndex]!.GetValue<int>();
                if (names[fileId]!.GetValue<string>() == path)
                {
                    branches.RemoveAt(index);
                }
            }
        }

        var inventory = Inventory(files);
        receipt["reportFileCount"] = inventory.Count;
        receipt["reportFileNamesSha256"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{string.Join('\n', inventory)}\n")));
        string marker = $"SF:{path}\n";
        int start = text.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidDataException("Missing context target");
        }

        int end = text.IndexOf("end_of_record\n", start, StringComparison.Ordinal) + "end_of_record\n".Length;
        return text.Remove(start, end - start);
    }

    /// <summary>Zeros all execution counts while preserving physical inventories and denominators.</summary>
    /// <param name="text">Original LCOV.</param>
    /// <param name="report">Mutable LLVM export.</param>
    /// <param name="receipt">Mutable copied receipt.</param>
    /// <returns>LCOV consistently describing zero line and branch execution.</returns>
    private static string ZeroCoverage(string text, JsonNode report, JsonObject receipt)
    {
        var data = report[DataKey]![0]!;
        foreach (var file in data[FilesKey]!.AsArray())
        {
            foreach (var segment in file!["segments"]!.AsArray())
            {
                segment![SegmentHitIndex] = 0;
            }

            ClearBranches(file[BranchesKey]!.AsArray());
            ClearSummary(file[SummaryKey]!);
        }

        foreach (var function in data[FunctionsKey]!.AsArray())
        {
            function![CountKey] = 0;
            ClearBranches(function[BranchesKey]!.AsArray());
            foreach (var region in function["regions"]!.AsArray())
            {
                region![RegionHitIndex] = 0;
            }
        }

        ClearSummary(data[TotalsKey]!);
        ClearSummary(receipt[ReportTotalsKey]!);
        string[] lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            lines[index] = ZeroLine(lines[index]);
        }

        return string.Join('\n', lines);
    }

    /// <summary>Zeros covered summary fields while retaining every denominator.</summary>
    /// <param name="summary">Coverage summary object.</param>
    private static void ClearSummary(JsonNode summary)
    {
        foreach (var dimension in summary.AsObject())
        {
            if (dimension.Value is JsonObject item && item.ContainsKey(CoveredKey))
            {
                item[CoveredKey] = 0;
                if (item.ContainsKey("percent"))
                {
                    item["percent"] = 0;
                }

                if (item.ContainsKey("notcovered"))
                {
                    item["notcovered"] = item[CountKey]!.DeepClone();
                }
            }
        }
    }

    /// <summary>Finds exactly one context file.</summary>
    /// <param name="files">File inventory.</param>
    /// <param name="path">Required filename.</param>
    /// <returns>The unique matching file.</returns>
    private static JsonNode FindFile(JsonArray files, string path)
    {
        JsonNode? result = null;
        foreach (var file in files)
        {
            if (file![FilenameKey]!.GetValue<string>() == path)
            {
                if (result is not null)
                {
                    throw new InvalidDataException("Duplicate context target");
                }

                result = file;
            }
        }

        return result ?? throw new InvalidDataException("Missing context target");
    }

    /// <summary>Builds the ordinal sorted filename inventory.</summary>
    /// <param name="files">Report files.</param>
    /// <returns>Sorted filenames.</returns>
    private static List<string> Inventory(JsonArray files)
    {
        var result = new List<string>();
        foreach (var file in files)
        {
            result.Add(file![FilenameKey]!.GetValue<string>());
        }

        result.Sort(StringComparer.Ordinal);
        return result;
    }

    /// <summary>Clears both execution sides of each branch.</summary>
    /// <param name="branches">Mutable branch records.</param>
    private static void ClearBranches(JsonArray branches)
    {
        foreach (var branch in branches)
        {
            branch![BranchTrueIndex] = 0;
            branch[BranchFalseIndex] = 0;
        }
    }

    /// <summary>Clears one physical LCOV execution field.</summary>
    /// <param name="line">Original record line.</param>
    /// <returns>Line with execution cleared when applicable.</returns>
    private static string ZeroLine(string line)
    {
        if (line.StartsWith(LineEntryPrefix, StringComparison.Ordinal) || line.StartsWith("BRDA:", StringComparison.Ordinal))
        {
            return $"{line[..(line.LastIndexOf(',') + 1)]}0";
        }

        if (line.StartsWith("LH:", StringComparison.Ordinal) || line.StartsWith("BRH:", StringComparison.Ordinal))
        {
            return $"{line[..(line.IndexOf(':') + 1)]}0";
        }

        if (line.StartsWith("FNDA:", StringComparison.Ordinal))
        {
            return $"FNDA:0{line[line.IndexOf(',')..]}";
        }

        return line.StartsWith("FNH:", StringComparison.Ordinal) ? "FNH:0" : line;
    }
}
