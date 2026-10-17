#!/usr/bin/env dotnet
#:property TargetFramework=net10.0
#:property Nullable=enable
#:property TreatWarningsAsErrors=true
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

/// <summary>Runs isolated adversarial copies through an already built coverage gate.</summary>
internal static class Controls
{
    /// <summary>Executes nine mutation groups without rebuilding or collecting coverage.</summary>
    /// <param name="args">Source root, original receipt, gate DLL or executable, and new output directory.</param>
    /// <returns>Zero only when each intended rejection is observed and originals remain unchanged.</returns>
    private static int Main(string[] args)
    {
        if (args.Length != 4) throw new ArgumentException("SOURCE_ROOT RECEIPT BUILT_GATE NEW_OUTPUT_DIRECTORY");
        string root = Path.GetFullPath(args[0]);
        string receiptPath = Path.GetFullPath(args[1]);
        var original = JsonNode.Parse(File.ReadAllText(receiptPath))!.AsObject();
        string lcovPath = original["lcovPath"]!.GetValue<string>();
        string jsonPath = original["jsonPath"]!.GetValue<string>();
        string lcov = File.ReadAllText(lcovPath);
        string json = File.ReadAllText(jsonPath);
        var originals = new Dictionary<string, string> { [receiptPath] = Hash(receiptPath), [lcovPath] = Hash(lcovPath), [jsonPath] = Hash(jsonPath) };
        foreach (var pin in original["sourceSha256"]!.AsObject()) originals.Add(Path.Combine(root, pin.Key), Hash(Path.Combine(root, pin.Key)));
        string output = Path.GetFullPath(args[3]);
        if (Directory.Exists(output)) throw new IOException("Output directory must not already exist");
        Directory.CreateDirectory(output);
        try
        {
            for (int control = 0; control < 9; control++)
            {
                Verify(originals);
                var receipt = original.DeepClone().AsObject();
                var report = JsonNode.Parse(json)!;
                string text = lcov;
                string expected;
                switch (control)
                {
                    case 0: expected = "SHA256 mismatch:"; break;
                    case 1: text = Duplicate(text, "DA:"); expected = "duplicate/invalid DA"; break;
                    case 2: text = Duplicate(text, "BRDA:"); expected = "duplicate/invalid BRDA"; break;
                    case 3: text = text[..text.LastIndexOf("end_of_record", StringComparison.Ordinal)]; expected = "truncated/empty LCOV"; break;
                    case 4: text = ChangeHit(text); expected = "JSON/LCOV DA mismatch:"; break;
                    case 5:
                        var summary = report["data"]![0]!["files"]![0]!["summary"]!["lines"]!;
                        summary["count"] = summary["count"]!.GetValue<long>() + 1;
                        expected = "JSON/LCOV totals mismatch:";
                        break;
                    case 6:
                        text = RemoveContext(text, report, receipt, Path.Combine(root, "native/rpf-window/src/clipboard.rs"));
                        expected = "full context/dependency report required";
                        break;
                    case 7: receipt["mergedRuns"] = 2; expected = "merged/filtered report"; break;
                    default:
                        text = ZeroCoverage(text, report, receipt);
                        expected = "aggregate product coverage below 98%";
                        break;
                }

                string prefix = Path.Combine(output, $"control-{control + 1:D2}");
                string lp = prefix + ".lcov";
                string jp = prefix + ".json";
                string rp = prefix + ".receipt.json";
                Create(lp, text);
                Create(jp, report.ToJsonString());
                receipt["lcovPath"] = lp;
                receipt["jsonPath"] = jp;
                receipt["lcovSha256"] = control == 0 ? new string('0', 64) : Hash(lp);
                receipt["jsonSha256"] = Hash(jp);
                Create(rp, receipt.ToJsonString());
                var start = new ProcessStartInfo { FileName = args[2].EndsWith(".dll", StringComparison.Ordinal) ? "dotnet" : args[2], RedirectStandardOutput = true, RedirectStandardError = true };
                if (args[2].EndsWith(".dll", StringComparison.Ordinal)) start.ArgumentList.Add(Path.GetFullPath(args[2]));
                foreach (string argument in new[] { root, lp, jp, rp }) start.ArgumentList.Add(argument);
                using var process = Process.Start(start) ?? throw new IOException("Gate process failed to start");
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                process.WaitForExit();
                string log = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
                Create(prefix + ".log", log);
                Verify(originals);
                if (process.ExitCode == 0 || !log.Contains("HOLD: " + expected, StringComparison.Ordinal)) throw new InvalidDataException($"Control {control + 1}: expected {expected}; see {prefix}.log");
                Console.WriteLine($"PASS control {control + 1}: {expected}");
            }
        }
        finally { Verify(originals); }
        return 0;
    }

    /// <summary>Hashes an existing immutable input.</summary>
    /// <param name="path">Input filename.</param>
    /// <returns>Lowercase SHA256 digest.</returns>
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Checks all retained source and report inputs.</summary>
    /// <param name="originals">Original path and digest pairs.</param>
    private static void Verify(Dictionary<string, string> originals)
    {
        foreach (var pair in originals) if (Hash(pair.Key) != pair.Value) throw new InvalidDataException("Original changed: " + pair.Key);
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
        int start = text.IndexOf("\n" + prefix, StringComparison.Ordinal) + 1;
        if (start == 0) throw new InvalidDataException(prefix);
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
            if (!lines[index].StartsWith("DA:", StringComparison.Ordinal)) continue;
            string[] pair = lines[index].Split(',');
            if (long.Parse(pair[1]) <= 0) continue;
            lines[index] = pair[0] + "," + (long.Parse(pair[1]) + 1);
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
        var data = report["data"]![0]!;
        var files = data["files"]!.AsArray();
        var removed = files.Single(file => file!["filename"]!.GetValue<string>() == path)!;
        foreach (string dimension in new[] { "lines", "branches" })
        {
            foreach (string key in new[] { "count", "covered" })
            {
                long decrement = removed["summary"]![dimension]![key]!.GetValue<long>();
                data["totals"]![dimension]![key] = data["totals"]![dimension]![key]!.GetValue<long>() - decrement;
                receipt["reportTotals"]![dimension]![key] = receipt["reportTotals"]![dimension]![key]!.GetValue<long>() - decrement;
            }
        }
        files.Remove(removed);
        foreach (var function in data["functions"]!.AsArray())
        {
            var names = function!["filenames"]!.AsArray();
            var branches = function["branches"]!.AsArray();
            for (int index = branches.Count - 1; index >= 0; index--)
            {
                int fileId = branches[index]![6]!.GetValue<int>();
                if (names[fileId]!.GetValue<string>() == path) branches.RemoveAt(index);
            }
        }
        string[] inventory = files.Select(file => file!["filename"]!.GetValue<string>()).Order(StringComparer.Ordinal).ToArray();
        receipt["reportFileCount"] = inventory.Length;
        receipt["reportFileNamesSha256"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', inventory) + "\n")));
        string marker = "SF:" + path + "\n";
        int start = text.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) throw new InvalidDataException("Missing context target");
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
        var data = report["data"]![0]!;
        foreach (var file in data["files"]!.AsArray())
        {
            foreach (var segment in file!["segments"]!.AsArray()) segment![2] = 0;
            foreach (var branch in file["branches"]!.AsArray()) { branch![4] = 0; branch[5] = 0; }
            ClearSummary(file["summary"]!);
        }
        foreach (var function in data["functions"]!.AsArray())
        {
            function!["count"] = 0;
            foreach (var branch in function["branches"]!.AsArray()) { branch![4] = 0; branch[5] = 0; }
            foreach (var region in function["regions"]!.AsArray()) region![4] = 0;
        }
        ClearSummary(data["totals"]!);
        ClearSummary(receipt["reportTotals"]!);
        string[] lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.StartsWith("DA:", StringComparison.Ordinal) || line.StartsWith("BRDA:", StringComparison.Ordinal)) lines[index] = line[..(line.LastIndexOf(',') + 1)] + "0";
            else if (line.StartsWith("LH:", StringComparison.Ordinal) || line.StartsWith("BRH:", StringComparison.Ordinal)) lines[index] = line[..(line.IndexOf(':') + 1)] + "0";
            else if (line.StartsWith("FNDA:", StringComparison.Ordinal)) lines[index] = "FNDA:0" + line[line.IndexOf(',')..];
            else if (line.StartsWith("FNH:", StringComparison.Ordinal)) lines[index] = "FNH:0";
        }
        return string.Join('\n', lines);
    }

    /// <summary>Zeros covered summary fields while retaining every denominator.</summary>
    /// <param name="summary">Coverage summary object.</param>
    private static void ClearSummary(JsonNode summary)
    {
        foreach (var dimension in summary.AsObject())
        {
            if (dimension.Value is JsonObject item && item.ContainsKey("covered"))
            {
                item["covered"] = 0;
                if (item.ContainsKey("percent")) item["percent"] = 0;
                if (item.ContainsKey("notcovered")) item["notcovered"] = item["count"]!.DeepClone();
            }
        }
    }
}
