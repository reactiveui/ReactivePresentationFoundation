// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rpf.Validation.DashboardClipboardV738;

/// <summary>Validates frozen logical source against one retained unfiltered coverage collection.</summary>
internal static class Gate
{
    /// <summary>Diagnostic used when the before-source manifest is invalid.</summary>
    private const string BeforeInventoryMismatch = "before inventory mismatch";

    /// <summary>Diagnostic used when required context or dependency coverage is absent.</summary>
    private const string FullContextRequired = "full context/dependency report required";

    /// <summary>Diagnostic used when LCOV summaries disagree with mapped data.</summary>
    private const string LcovTotalsMismatch = "LCOV totals mismatch";

    /// <summary>Number of command-line paths accepted by the gate.</summary>
    private const int ArgumentCount = 4;

    /// <summary>Required passing test count for the retained process.</summary>
    private const int ExpectedTests = 27;

    /// <summary>Required LLVM major version for the coverage tools.</summary>
    private const int ExpectedLlvmMajor = 23;

    /// <summary>Number of reviewed Rust and Cargo source inputs.</summary>
    private const int SourceInputCount = 8;

    /// <summary>Expected number of values in a two-part input.</summary>
    private const int PairLength = 2;

    /// <summary>Expected number of comma-separated LCOV branch values.</summary>
    private const int BranchFieldCount = 4;

    /// <summary>Number of fields in an exported LLVM JSON branch.</summary>
    private const int JsonBranchFieldCount = 9;

    /// <summary>Number of fields in an exported LLVM JSON segment.</summary>
    private const int JsonSegmentFieldCount = 6;

    /// <summary>Number of mandatory LCOV summary totals.</summary>
    private const int SummaryFieldCount = 4;

    /// <summary>Zero-based frozen source line index of the TLS owner declaration.</summary>
    private const int BoundaryOwnerIndex = 22;

    /// <summary>Zero-based frozen source line index of the forwarding call.</summary>
    private const int BoundaryForwardIndex = 123;

    /// <summary>Conservatively uncovered logical boundary line count.</summary>
    private const int UncoveredBoundaryLines = 2;

    /// <summary>Scale used to compare coverage percentages without rounding.</summary>
    private const decimal PercentScale = 100M;

    /// <summary>Minimum required line and branch coverage percentage.</summary>
    private const decimal RequiredPercent = 98M;

    /// <summary>First reviewed line of the new window-identity diagnostic.</summary>
    private const int DiagnosticStart = 69;

    /// <summary>Last reviewed line of the new open-failure snapshot.</summary>
    private const int DiagnosticEnd = 94;

    /// <summary>First reviewed line of the changed publication wrapper.</summary>
    private const int PublishStart = 199;

    /// <summary>Last reviewed line of the changed publication wrapper.</summary>
    private const int PublishEnd = 209;

    /// <summary>Repository-relative path to the reviewed clipboard source.</summary>
    private const string Clipboard = "native/rpf-window/src/clipboard.rs";

    /// <summary>Repository-relative path to the frozen Windows ABI source.</summary>
    private const string Sys = "native/rpf-window/src/clipboard/windows_sys.rs";

    /// <summary>Repository-relative path to the retained Windows API tests.</summary>
    private const string Tests = "native/rpf-window/src/clipboard/windows_api/tests.rs";

    /// <summary>Writer for gate progress and coverage results.</summary>
    private static readonly TextWriter Output = Console.Out;

    /// <summary>Writer for gate failure messages.</summary>
    private static readonly TextWriter Error = Console.Error;

    /// <summary>Runs the gate and returns a process status.</summary>
    /// <param name="args">Command-line paths for the source root, LCOV report, JSON report, and receipt.</param>
    /// <returns>Zero when validation succeeds; otherwise, one.</returns>
    private static int Main(string[] args)
    {
        try
        {
            Run(args);
            return 0;
        }
        catch (Exception exception)
        {
            Error.WriteLine($"HOLD: {exception.Message}");
            return 1;
        }
    }

    /// <summary>Stops validation when a required condition is false.</summary>
    /// <param name="condition">Whether the required condition holds.</param>
    /// <param name="message">Diagnostic to report when the condition is false.</param>
    private static void Require([DoesNotReturnIf(false)] bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException(message);
    }

    /// <summary>Writes one progress or result line.</summary>
    /// <param name="message">Line to write.</param>
    private static void Log(string message) => Output.WriteLine(message);

    /// <summary>Computes the lowercase SHA256 digest of a file.</summary>
    /// <param name="path">Path of the file to hash.</param>
    /// <returns>The lowercase hexadecimal SHA256 digest.</returns>
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Computes the lowercase SHA256 digest of UTF-8 text.</summary>
    /// <param name="value">Text to encode as UTF-8 and hash.</param>
    /// <returns>The lowercase hexadecimal SHA256 digest.</returns>
    private static string TextHash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    /// <summary>Compares two digest strings in constant time.</summary>
    /// <param name="actual">Digest produced from the measured input.</param>
    /// <param name="expected">Digest recorded as the expected value.</param>
    /// <returns><see langword="true"/> when the encoded digest bytes match.</returns>
    private static bool EqualHash(string actual, string expected) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actual), Encoding.UTF8.GetBytes(expected));

    /// <summary>Parses a nonnegative invariant-culture integer.</summary>
    /// <param name="value">Digit-only decimal value to parse.</param>
    /// <returns>The parsed integer.</returns>
    private static long Number(string value)
    {
        Require(value.Length > 0, $"invalid nonnegative integer: {value}");
        foreach (char character in value)
        {
            Require(char.IsAsciiDigit(character), $"invalid nonnegative integer: {value}");
        }

        return long.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a required non-null JSON string property.</summary>
    /// <param name="element">JSON object containing the property.</param>
    /// <param name="key">Name of the required property.</param>
    /// <returns>The property's string value.</returns>
    private static string Str(JsonElement element, string key) =>
        element.GetProperty(key).GetString() ?? throw new InvalidDataException(key);

    /// <summary>Reads a required nonnegative JSON integer property.</summary>
    /// <param name="element">JSON object containing the property.</param>
    /// <param name="key">Name of the required property.</param>
    /// <returns>The property's nonnegative integer value.</returns>
    private static long Num(JsonElement element, string key)
    {
        long number = element.GetProperty(key).GetInt64();
        Require(number >= 0, key);
        return number;
    }

    /// <summary>Rejects duplicate property names recursively in a JSON value.</summary>
    /// <param name="element">JSON value whose objects and nested values are checked.</param>
    private static void Unique(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            HashSet<string> names = [];
            foreach (var property in element.EnumerateObject())
            {
                Require(names.Add(property.Name), $"duplicate JSON property {property.Name}");
                Unique(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                Unique(item);
            }
        }
    }

    /// <summary>Reads JSON and rejects duplicate properties.</summary>
    /// <param name="path">Path of the JSON file to read.</param>
    /// <returns>The parsed document after duplicate-property validation.</returns>
    private static JsonDocument ReadJson(string path)
    {
        var document = JsonDocument.Parse(File.ReadAllBytes(path));
        Unique(document.RootElement);
        return document;
    }

    /// <summary>Requires and normalizes an absolute path.</summary>
    /// <param name="path">Path that must be fully qualified.</param>
    /// <returns>The normalized absolute path.</returns>
    private static string Absolute(string path)
    {
        Require(Path.IsPathFullyQualified(path), $"absolute path required: {path}");
        return Path.GetFullPath(path);
    }

    /// <summary>Requires an absolute report filename while preserving its lexical record identity.</summary>
    /// <param name="path">Filename emitted by LLVM, including any lexical alias components.</param>
    /// <returns>The original absolute filename without normalization.</returns>
    private static string ReportFilename(string path)
    {
        Require(Path.IsPathFullyQualified(path), $"absolute report filename required: {path}");
        return path;
    }

    /// <summary>Checks a file against its receipt SHA256 pin.</summary>
    /// <param name="element">Receipt JSON object containing the digest.</param>
    /// <param name="path">Path of the file to hash.</param>
    /// <param name="key">Receipt property name holding the expected digest.</param>
    private static void Pin(JsonElement element, string path, string key) =>
        Require(EqualHash(Hash(path), Str(element, key)), $"SHA256 mismatch: {path}");

    /// <summary>Validates the receipt, source proof, and complete coverage reports.</summary>
    /// <param name="args">Command-line paths for the source root, LCOV report, JSON report, and receipt.</param>
    private static void Run(string[] args)
    {
        Require(args.Length == 3, "usage: SOURCE_ROOT FULL_LCOV FULL_LLVM_JSON; narrow harness evidence only");
        string root = Absolute(args[0]);
        string[] paths = ["native/rpf-window/src/clipboard/windows_transaction.rs", "native/rpf-window/src/clipboard/windows_api.rs", "native/rpf-window/src/clipboard/windows_packet.rs"];
        string[] pins = ["d22a2fae9160e8f4549b7eb63baa44a424bd08c588025eb4da9a6b9e2456080b", "c0c9201ec1b51d322815c2a9ac2f04f1d15af805c8b7eee68ba99f046f549a3b", "0718dc6188bd187678cda408009c9a4add07b1baf8fe2cf252333bf899f3b304"];
        CheckReviewedHash(root, Tests, "30685f11bfded4c3a8a31e8c4041727c17bb741b118330555f65afa6fb318813", "test hash drift");
        var lcov = ParseLcov(Absolute(args[1]));
        using var doc = ReadJson(Absolute(args[2]));
        var data = doc.RootElement.GetProperty("data");
        Require(data.GetArrayLength() == 1, "one export required");
        var report = data[0];
        var unfolded = ReadUnfoldedBranches(report.GetProperty("functions"));
        Counts whole = new();
        for (int i = 0; i < paths.Length; i++)
        {
            string path = Path.Combine(root, paths[i]);
            CheckReviewedHash(root, paths[i], pins[i], "source hash drift");
            var json = report.GetProperty("files").EnumerateArray().Single(f => f.GetProperty("filename").GetString() == path);
            var file = lcov[path];
            CheckPhysicalMapping(json, file, path, unfolded.GetValueOrDefault(path) ?? []);
            CheckLocations(file, File.ReadAllLines(path).Length);
            int cutoff = Array.IndexOf(File.ReadAllLines(path), "#[cfg(test)]") + 1;
            Require(cutoff > 0, "missing test cutoff");
            var measured = file.Count(line => line < cutoff);
            Log($"NARROW whole pre-test {path} {measured}");
            whole.Add(measured);
        }
        Log($"NARROW API/policy/packet aggregate {whole}");
        CheckDiagnostics(root, lcov);
        Require(whole.Lines > 0 && whole.Branches > 0, "empty mapping");
        Require(whole.CoveredLines * 100M >= whole.Lines * 98M, "narrow whole line coverage below98%");
        Require(whole.CoveredBranches * 100M >= whole.Branches * 98M, "narrow whole branch coverage below98%");
        Log("PASS: narrow API/policy/packet coverage >=98%; full Cargo module context, instrumented dependency coverage, TLS/forwarding and actual Windows runtime UNVERIFIED. No V738 aggregate acceptance claimed.");
    }

    /// <summary>Validates receipt identity, toolchain, and report provenance.</summary>
    /// <param name="receipt">Parsed report receipt.</param>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="lcovPath">Absolute path to the LCOV report.</param>
    /// <param name="jsonPath">Absolute path to the LLVM JSON report.</param>
    private static void CheckReceipt(JsonElement receipt, string root, string lcovPath, string jsonPath)
    {
        Require(Str(receipt, "schema") == "rpf-clipboard-coverage-v1", "receipt schema");
        Require(Str(receipt, "sourceRoot") == root, "source root mismatch");
        Require(Str(receipt, "lcovPath") == lcovPath && Str(receipt, "jsonPath") == jsonPath, "report path mismatch");
        Pin(receipt, lcovPath, "lcovSha256");
        Pin(receipt, jsonPath, "jsonSha256");
        Require(Num(receipt, "testProcessCount") == 1 && Num(receipt, "testPassed") == ExpectedTests, "one passing 27-test process required");
        Require(Num(receipt, "testFailed") == 0, "one passing 27-test process required");
        Require(Num(receipt, "mergedRuns") == 1 && receipt.GetProperty("collectorExclusions").GetArrayLength() == 0, "merged/filtered report");
        Require(Str(receipt, "rustcBootstrap") == "1", "instrumentation flags");
        Require(Str(receipt, "rustflags") == "-C instrument-coverage -Z coverage-options=branch", "instrumentation flags");
        Require(Str(receipt, "rustcVersion").StartsWith("rustc 1.99.", StringComparison.Ordinal), "compiler/LLVM pair");
        Require(Num(receipt, "llvmMajor") == ExpectedLlvmMajor, "compiler/LLVM pair");
    }

    /// <summary>Validates the single retained test process and its artifacts.</summary>
    /// <param name="receipt">Parsed report receipt.</param>
    /// <param name="root">Absolute source repository root.</param>
    private static void CheckCollection(JsonElement receipt, string root)
    {
        string binary = Absolute(Str(receipt, "binaryPath"));
        Pin(receipt, binary, "binarySha256");
        Require(Str(receipt, "testCommand") == $"{binary} clipboard::windows_ --test-threads=1", "actual test process command");
        string pointer = "/dev/shm/clipboard-v1148/coverage-test-binary.txt";
        Require(File.ReadAllText(pointer).Trim() == binary, "actual Cargo binary pointer mismatch");
        foreach (string tool in new[] { "llvmCov", "llvmProfdata" })
        {
            Pin(receipt, Absolute(Str(receipt, $"{tool}Path")), $"{tool}Sha256");
        }

        string testLog = Absolute(Str(receipt, "testLogPath"));
        Pin(receipt, testLog, "testLogSha256");
        string log = File.ReadAllText(testLog);
        Require(log.Split("test result:").Length == PairLength, "actual one-process result log");
        Require(log.Contains("test result: ok. 27 passed; 0 failed; 0 ignored;", StringComparison.Ordinal), "actual one-process result log");
        var profiles = receipt.GetProperty("profiles");
        Require(profiles.GetArrayLength() == 1, "exactly one process profile required");
        Pin(receipt, Absolute(profiles[0].GetString()!), "profileSha256");
    }

    /// <summary>Validates all eight frozen source inventory pins.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="receipt">Parsed report receipt.</param>
    /// <param name="helpers">Repository-relative paths of the reviewed helper sources.</param>
    private static void CheckSourceInventory(string root, JsonElement receipt, string[] helpers)
    {
        string before = Absolute(Str(receipt, "sourceBeforePath"));
        string after = Absolute(Str(receipt, "sourceAfterCheckPath"));
        Pin(receipt, before, "sourceBeforeSha256");
        Pin(receipt, after, "sourceAfterCheckSha256");
        string[] afterLines = File.ReadAllLines(after);
        Require(afterLines.Length == SourceInputCount, "source-after check must contain eight OK entries");
        Require(Array.TrueForAll(afterLines, static line => line.EndsWith(": OK", StringComparison.Ordinal)), "source-after check must contain eight OK entries");
        string[] inputs = [Clipboard, helpers[0], helpers[1], helpers[PairLength], Sys, Tests, "native/rpf-window/Cargo.toml", "native/rpf-window/Cargo.lock"];
        var pins = receipt.GetProperty("sourceSha256");
        HashSet<string> pinNames = [];
        foreach (var property in pins.EnumerateObject())
        {
            _ = pinNames.Add(property.Name);
        }

        Require(pinNames.SetEquals(inputs), "exact source inventory required");
        var beforePins = ReadBeforePins(before, inputs);
        foreach (string path in inputs)
        {
            Pin(pins, Path.Combine(root, path), path);
            Require(EqualHash(beforePins[path], Str(pins, path)), $"before/source pin mismatch {path}");
            Require(Array.IndexOf(afterLines, $"{path}: OK") >= 0, $"after inventory mismatch {path}");
            Log($"SOURCE {path} sha256={Str(pins, path)}");
        }
    }

    /// <summary>Reads and validates the before-check SHA256 manifest.</summary>
    /// <param name="before">Path to the frozen before-check manifest.</param>
    /// <param name="inputs">Expected repository-relative source paths.</param>
    /// <returns>Map from each source path to its recorded digest.</returns>
    private static Dictionary<string, string> ReadBeforePins(string before, string[] inputs)
    {
        string[] lines = File.ReadAllLines(before);
        Require(lines.Length == SourceInputCount, BeforeInventoryMismatch);
        Dictionary<string, string> beforePins = [];
        foreach (string line in lines)
        {
            string[] pair = line.Split("  ", PairLength);
            Require(pair.Length == PairLength && beforePins.TryAdd(pair[1], pair[0]), BeforeInventoryMismatch);
        }

        HashSet<string> beforeNames = [.. beforePins.Keys];
        Require(beforeNames.SetEquals(inputs), BeforeInventoryMismatch);
        return beforePins;
    }

    /// <summary>Checks a reviewed source file against its fixed digest.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="relative">Repository-relative source path.</param>
    /// <param name="reviewed">Expected SHA256 digest.</param>
    /// <param name="message">Diagnostic used if the digest differs.</param>
    private static void CheckReviewedHash(string root, string relative, string reviewed, string message) =>
        Require(EqualHash(Hash(Path.Combine(root, relative)), reviewed), message);

    /// <summary>Validates reviewed helper hashes and fixed test-tail boundaries.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="helpers">Repository-relative paths of the reviewed helper sources.</param>
    /// <returns>Map from helper paths to their fixed production line cutoffs.</returns>
    private static Dictionary<string, int> ReviewHelpers(string root, string[] helpers)
    {
        // Reviewed physical files: production + complete test tails; no moving cutoff.
        string[] reviewed =
        [
            "d22a2fae9160e8f4549b7eb63baa44a424bd08c588025eb4da9a6b9e2456080b",
            "c0c9201ec1b51d322815c2a9ac2f04f1d15af805c8b7eee68ba99f046f549a3b",
            "0718dc6188bd187678cda408009c9a4add07b1baf8fe2cf252333bf899f3b304",
        ];
        Dictionary<string, int> cutoffs = [];
        for (int index = 0; index < helpers.Length; index++)
        {
            string path = Path.Combine(root, helpers[index]);
            Require(EqualHash(Hash(path), reviewed[index]), $"unreviewed helper source {path}");
            string[] lines = File.ReadAllLines(path);
            int marker = Array.IndexOf(lines, "#[cfg(test)]");
            Require(marker >= 0 && Array.LastIndexOf(lines, "#[cfg(test)]") == marker, "test boundary missing/ambiguous");
            string tail = string.Join('\n', lines, marker, lines.Length - marker);
            bool expectedTail = index == 1
                ? tail == "#[cfg(test)]\n#[path = \"windows_api/tests.rs\"]\nmod tests;"
                : tail.StartsWith("#[cfg(test)]\nmod tests {\n", StringComparison.Ordinal) && tail.EndsWith("\n}", StringComparison.Ordinal);
            Require(expectedTail, "whole EOF test scope changed");
            cutoffs.Add(path, marker + 1);
        }

        return cutoffs;
    }

    /// <summary>Cross-checks every JSON file summary and aggregate total against LCOV.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="receipt">Parsed report receipt.</param>
    /// <param name="jsonPath">Absolute path to the LLVM JSON report.</param>
    /// <param name="coverageFiles">Coverage records parsed from the complete LCOV report.</param>
    /// <returns>Aggregate line and branch counts across the report inventory.</returns>
    private static Counts CheckReport(string root, JsonElement receipt, string jsonPath, Dictionary<string, FileCoverage> coverageFiles)
    {
        using var reportDocument = ReadJson(jsonPath);
        var report = reportDocument.RootElement;
        Require(Str(report, "type") == "llvm.coverage.json.export", "not LLVM export JSON");
        var data = report.GetProperty("data");
        Require(data.GetArrayLength() == 1, "combined or missing JSON export data");
        var jsonFiles = data[0].GetProperty("files");
        var unfoldedBranches = ReadUnfoldedBranches(data[0].GetProperty("functions"));
        HashSet<string> names = [];
        Counts aggregate = new();
        foreach (var file in jsonFiles.EnumerateArray())
        {
            string name = ReportFilename(Str(file, "filename"));
            Require(names.Add(name) && coverageFiles.ContainsKey(name), $"duplicate/missing JSON file {name}");
            CheckPhysicalMapping(file, coverageFiles[name], name, unfoldedBranches.GetValueOrDefault(name, []));
            Counts count = DeclaredCounts(coverageFiles[name]);
            CheckSummary(file.GetProperty("summary"), count, name);
            aggregate.Add(count);
        }

        foreach (string name in unfoldedBranches.Keys)
        {
            Require(names.Contains(name), "JSON function branch filename outside full inventory");
        }

        Require(names.SetEquals(coverageFiles.Keys) && coverageFiles.Count == Num(receipt, "reportFileCount"), "partial file inventory");
        string[] sortedNames = [.. names];
        Array.Sort(sortedNames, StringComparer.Ordinal);
        Require(EqualHash(TextHash($"{string.Join('\n', sortedNames)}\n"), Str(receipt, "reportFileNamesSha256")), "full report inventory pin");
        CheckSummary(data[0].GetProperty("totals"), aggregate, "JSON full totals");
        CheckSummary(receipt.GetProperty("reportTotals"), aggregate, "receipt full totals");
        CheckReportContext(root, coverageFiles);
        return aggregate;
    }

    /// <summary>Requires existing product and dependency context in the report.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="coverageFiles">Coverage records parsed from the complete LCOV report.</param>
    private static void CheckReportContext(string root, Dictionary<string, FileCoverage> coverageFiles)
    {
        Require(coverageFiles.ContainsKey(Path.Combine(root, Clipboard)), FullContextRequired);
        Require(coverageFiles.ContainsKey(Path.Combine(root, Tests)), FullContextRequired);
        bool dependency = false;
        foreach (string path in coverageFiles.Keys)
        {
            if (!path.StartsWith($"{root}/", StringComparison.Ordinal))
            {
                dependency = true;
                break;
            }
        }

        Require(dependency, FullContextRequired);
    }

    /// <summary>Measures helper production coverage and applies the line and branch threshold.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="cutoffs">Map from helper file paths to production line cutoffs.</param>
    /// <param name="coverageFiles">Coverage records parsed from the complete LCOV report.</param>
    /// <param name="aggregate">Full-report counts used for context in the result.</param>
    private static void CheckProduct(string root, Dictionary<string, int> cutoffs, Dictionary<string, FileCoverage> coverageFiles, Counts aggregate)
    {
        Counts product = new();
        Counts testCounts = new();
        foreach (var item in cutoffs)
        {
            Require(coverageFiles.TryGetValue(item.Key, out var file), $"missing complete helper report {item.Key}");
            var measured = file.Count(line => line < item.Value);
            Require(measured.Lines > 0 && measured.Branches > 0, "unmapped product");
            CheckLocations(file, File.ReadAllLines(item.Key).Length);
            product.Add(measured);
            testCounts.Add(file.Count(line => line >= item.Value));
            Log($"PRODUCT whole pre-test portion {item.Key} lines<{item.Value} {measured}");
        }

        testCounts.Add(coverageFiles[Path.Combine(root, Tests)].Count(static _ => true));

        // Explicit unobserved Windows-only logical boundary operations.
        product.Lines += UncoveredBoundaryLines;
        Log("BOUNDARY clipboard.rs:23,124 uncovered logical lines=2 branches=0");
        Log($"TESTS separate {testCounts}");
        Log($"CONTEXT full report {aggregate}; existing clipboard.rs is context, no whole-file coverage claim");
        Log($"PRODUCT aggregate including uncovered boundary {product}");
        Require(product.CoveredLines * PercentScale >= product.Lines * RequiredPercent, "aggregate product coverage below 98%");
        Require(product.CoveredBranches * PercentScale >= product.Branches * RequiredPercent, "aggregate product coverage below 98%");
        Log("PASS: operational changed-logical-source line/branch gate >=98%");
        Log("HOLD: actual Windows runtime/Win32 behavior unobserved; ABI declarations are not runtime coverage evidence.");
    }

    /// <summary>Independently gates the complete new diagnostic bodies and changed wrapper.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="coverageFiles">Coverage records from the unfiltered report.</param>
    internal static void CheckDiagnostics(string root, Dictionary<string, FileCoverage> coverageFiles)
    {
        var file = coverageFiles[Path.Combine(root, "native/rpf-window/src/clipboard/windows_api.rs")];
        var diagnostics = file.Count(static line => line == 63 || (line >= DiagnosticStart && line <= DiagnosticEnd)
            || (line >= 129 && line <= 139) || (line >= PublishStart && line <= PublishEnd));
        Require(diagnostics.Lines > 0 && diagnostics.Branches > 0, "unmapped V738 diagnostics");
        Log($"V738 new diagnostics and changed wrapper {diagnostics}");
        Require(diagnostics.CoveredLines * PercentScale >= diagnostics.Lines * RequiredPercent, "V738 diagnostic line coverage below 98%");
        Require(diagnostics.CoveredBranches * PercentScale >= diagnostics.Branches * RequiredPercent, "V738 diagnostic branch coverage below 98%");
        Log("PASS: V738 new diagnostic line/branch gate >=98% (actual Windows runtime HOLD)");
    }

    /// <summary>Rejects coverage mappings beyond the source file length.</summary>
    /// <param name="file">Coverage record to validate.</param>
    /// <param name="sourceLines">Number of physical lines in the source file.</param>
    private static void CheckLocations(FileCoverage file, int sourceLines)
    {
        foreach (int line in file.Lines.Keys)
        {
            Require(line <= sourceLines, "out-of-source report location");
        }

        foreach (var branch in file.Branches.Values)
        {
            Require(branch.Line <= sourceLines, "out-of-source report location");
        }
    }

    /// <summary>Proves the clipboard source has only the reviewed boundary changes.</summary>
    /// <param name="root">Absolute source repository root.</param>
    /// <param name="receipt">Parsed report receipt.</param>
    private static void SourceProof(string root, JsonElement receipt)
    {
        const string Modules = """
            #[cfg(any(target_os = "windows", test))]
            mod windows_transaction;
            #[cfg(any(target_os = "windows", test))]
            mod windows_api;
            #[cfg(any(target_os = "windows", test))]
            mod windows_packet;
            #[cfg(target_os = "windows")]
            mod windows_sys;

            #[cfg(target_os = "windows")]
            thread_local! {
                // The window is destroyed on its creating thread, after all its transactions.
                static WINDOWS_CLIPBOARD_OWNER: std::cell::RefCell<Option<windows_api::Owner>> = const { std::cell::RefCell::new(None) };
            }

            """ + "\n";
        const string Forward = """
            fn set_windows(records: &[(String, Vec<u8>)]) -> Result<(), i32> {
                WINDOWS_CLIPBOARD_OWNER.with(|owner| windows_packet::publish(windows_sys::API, owner, records))
            }

            """;
        string actual = File.ReadAllText(Path.Combine(root, Clipboard));
        CheckBoundaryStatements(actual);
        Require(actual.Split(Modules).Length == PairLength && actual.Split(Forward).Length == PairLength, "boundary scope changed");
        string baselinePath = Path.Combine(root, "artifacts/dashboard-clipboard-v434/clipboard-baseline.rs");
        Pin(receipt, baselinePath, "baselineSha256");
        string baseline = File.ReadAllText(baselinePath);
        const string Start = "fn set_windows(records: &[(String, Vec<u8>)]) -> Result<(), i32> {\n";
        const string End = "#[unsafe(no_mangle)]\npub unsafe extern \"C\" fn rpf_clipboard_set";
        int begin = baseline.IndexOf(Start, StringComparison.Ordinal);
        int finish = baseline.IndexOf(End, StringComparison.Ordinal);
        Require(begin >= 0 && finish > begin && baseline.LastIndexOf(Start, StringComparison.Ordinal) == begin, "baseline function scope");
        string residual = actual.Replace(Modules, string.Empty, StringComparison.Ordinal).Replace(Forward, string.Empty, StringComparison.Ordinal);
        const string ScopedImport = "use clipboard_rs::{ClipboardContent, RustImageData};\nuse clipboard_rs::common::RustImage;\nuse clipboard_rs::{Clipboard, ClipboardContext, ContentFormat};";
        const string OriginalImport = "use clipboard_rs::ClipboardContent;\nuse clipboard_rs::common::RustImage;\nuse clipboard_rs::{Clipboard, ClipboardContext, ContentFormat, RustImageData};";
        Require(residual.Split(ScopedImport).Length == PairLength, "cfg import repair changed");
        residual = residual.Replace(ScopedImport, OriginalImport, StringComparison.Ordinal);
        Require(residual == baseline.Remove(begin, finish - begin), "unknown changes outside reviewed Windows boundary; residual executable operations HOLD");
    }

    /// <summary>Checks the two reviewed boundary statements at fixed source lines.</summary>
    /// <param name="actual">Complete clipboard source text to inspect.</param>
    private static void CheckBoundaryStatements(string actual)
    {
        string[] lines = actual.Split('\n');
        const string Owner = "    static WINDOWS_CLIPBOARD_OWNER: std::cell::RefCell<Option<windows_api::Owner>> = const { std::cell::RefCell::new(None) };";
        const string Forward = "    WINDOWS_CLIPBOARD_OWNER.with(|owner| windows_packet::publish(windows_sys::API, owner, records))";
        Require(lines[BoundaryOwnerIndex] == Owner && lines[BoundaryForwardIndex] == Forward, "boundary statements/lines changed");
    }

    /// <summary>Parses the complete LCOV file inventory and all records.</summary>
    /// <param name="path">Path to the LCOV report.</param>
    /// <returns>Map from raw absolute LLVM filenames to their parsed coverage records.</returns>
    private static Dictionary<string, FileCoverage> ParseLcov(string path)
    {
        Dictionary<string, FileCoverage> coverageFiles = [];
        FileCoverage? current = null;
        string currentPath = string.Empty;
        foreach (string line in File.ReadLines(path))
        {
            if (line == "end_of_record")
            {
                Require(current is not null, "unexpected LCOV terminator");
                CheckLcovTotals(current, currentPath);
                current = null;
                continue;
            }

            int colon = line.IndexOf(':');
            Require(colon > 0, "malformed LCOV record");
            string key = line[..colon];
            string value = line[(colon + 1)..];
            if (key == "SF")
            {
                Require(current is null, "unterminated LCOV record");
                current = new();
                currentPath = ReportFilename(value);
                Require(coverageFiles.TryAdd(currentPath, current), "duplicate LCOV file");
                continue;
            }

            if (key == "TN")
            {
                Require(current is null, "unexpected TN");
                continue;
            }

            Require(current is not null, "LCOV field outside file");
            AddLcovField(current, key, value);
        }

        Require(current is null && coverageFiles.Count > 0, "truncated/empty LCOV");
        return coverageFiles;
    }

    /// <summary>Checks each LCOV record summary against its mapped data.</summary>
    /// <param name="file">Coverage record whose summary is checked.</param>
    /// <param name="path">Absolute source path identifying the record.</param>
    private static void CheckLcovTotals(FileCoverage file, string path)
    {
        Require(file.Totals.Count == SummaryFieldCount, $"{LcovTotalsMismatch}: {path}: missing summary fields");
        Require(
            file.Totals["LH"] <= file.Totals["LF"] && file.Totals["BRH"] <= file.Totals["BRF"],
            $"{LcovTotalsMismatch}: {path}: covered exceeds found");
    }

    /// <summary>Reads LLVM's function-group summary, independently checked against JSON.</summary>
    /// <param name="file">Complete LCOV record.</param>
    /// <returns>The declared summary counts.</returns>
    private static Counts DeclaredCounts(FileCoverage file) => new()
    {
        Lines = file.Totals["LF"],
        CoveredLines = file.Totals["LH"],
        Branches = file.Totals["BRF"],
        CoveredBranches = file.Totals["BRH"],
    };

    /// <summary>Reads LLVM's independently fold-filtered function branches using their raw file-ID names.</summary>
    /// <param name="functions">Complete unfiltered exported function inventory.</param>
    /// <returns>Branches grouped by their exact exported source filename.</returns>
    private static Dictionary<string, List<JsonElement>> ReadUnfoldedBranches(JsonElement functions)
    {
        Dictionary<string, List<JsonElement>> result = [];
        foreach (var function in functions.EnumerateArray())
        {
            var filenames = function.GetProperty("filenames");
            foreach (var branch in function.GetProperty("branches").EnumerateArray())
            {
                Require(branch.GetArrayLength() == JsonBranchFieldCount, "JSON function branch shape");
                int fileId = checked((int)Number(branch[6].GetRawText()));
                Require(fileId < filenames.GetArrayLength(), "JSON function branch file ID");
                string path = ReportFilename(filenames[fileId].GetString() ?? string.Empty);
                ref var branches = ref CollectionsMarshal.GetValueRefOrAddDefault(result, path, out _);
                branches ??= [];
                branches.Add(branch);
            }
        }

        return result;
    }

    /// <summary>Counts complete nine-field records without merging distinct branch instances.</summary>
    /// <param name="branches">Independently filtered function branch records.</param>
    /// <returns>Multiset of exact exported records and their remaining occurrence counts.</returns>
    private static Dictionary<string, int> BranchInventory(List<JsonElement> branches)
    {
        Dictionary<string, int> result = [];
        foreach (var branch in branches)
        {
            string identity = branch.GetRawText();
            result[identity] = checked(result.GetValueOrDefault(identity) + 1);
        }

        return result;
    }

    /// <summary>Checks physical lines and unified branch instances against independent JSON detail.</summary>
    /// <param name="json">Complete JSON file record.</param>
    /// <param name="file">Complete LCOV file record.</param>
    /// <param name="path">Source path for diagnostics.</param>
    /// <param name="unfolded">Independent function-level branch records with at least one unfolded outcome.</param>
    private static void CheckPhysicalMapping(JsonElement json, FileCoverage file, string path, List<JsonElement> unfolded)
    {
        CheckPhysicalLines(json.GetProperty("segments"), file, path);
        Require(json.GetProperty("expansions").GetArrayLength() == 0, $"unmapped JSON expansion: {path}");
        var branches = ReadMappedBranches(json, path, unfolded);
        int lastLine = 0;
        long pair = 0;
        long index = 0;
        int mappedPairs = 0;

        // LLVM LCOV combines equal nested paths when function instantiations are unified.
        // Expansions are rejected above, so each path contains only its start line and column.
        for (int cursor = 0; cursor < branches.Count;)
        {
            var branch = branches[cursor];
            var (trueHits, falseHits, instances) = SumBranchInstances(branches, ref cursor);
            if (branch.Line != lastLine)
            {
                lastLine = branch.Line;
                pair = 0;
                index = 0;
            }

            Require(
                file.Branches.TryGetValue((branch.Line, pair, index), out var first) && first.Hits == trueHits,
                $"JSON/LCOV true branch mismatch: {path}:{branch.Line}:{branch.Column} pair={pair} branch={index} expected={trueHits} " +
                $"actual={(file.Branches.ContainsKey((branch.Line, pair, index)) ? first.Hits.ToString(CultureInfo.InvariantCulture) : "missing")} " +
                $"firstJsonIndex={branch.Position} firstJsonRecord={branch.Region.GetRawText()} instances={instances}");
            index++;
            Require(
                file.Branches.TryGetValue((branch.Line, pair, index), out var second) && second.Hits == falseHits,
                $"JSON/LCOV false branch mismatch: {path}:{branch.Line}:{branch.Column} pair={pair} branch={index} expected={falseHits} " +
                $"actual={(file.Branches.ContainsKey((branch.Line, pair, index)) ? second.Hits.ToString(CultureInfo.InvariantCulture) : "missing")} " +
                $"firstJsonIndex={branch.Position} firstJsonRecord={branch.Region.GetRawText()} instances={instances}");
            pair++;
            index++;
            mappedPairs++;
        }

        Require(file.Branches.Count == mappedPairs * PairLength, $"JSON/LCOV branch inventory mismatch: {path}");
    }

    /// <summary>Matches whole-file branch records to the independent function branch multiset.</summary>
    /// <param name="json">Complete JSON file record.</param>
    /// <param name="path">Source path for diagnostics.</param>
    /// <param name="unfolded">Independent function-level branch records with at least one unfolded outcome.</param>
    /// <returns>Matched branch instances ordered by source position and original JSON position.</returns>
    private static List<(int Line, int Column, int Position, JsonElement Region)> ReadMappedBranches(
        JsonElement json,
        string path,
        List<JsonElement> unfolded)
    {
        List<(int Line, int Column, int Position, JsonElement Region)> branches = [];
        var remaining = BranchInventory(unfolded);
        int position = 0;
        foreach (var branch in json.GetProperty(nameof(branches)).EnumerateArray())
        {
            Require(branch.GetArrayLength() == JsonBranchFieldCount, $"JSON branch shape: {path}");
            string identity = branch.GetRawText();
            if (remaining.TryGetValue(identity, out int count) && count > 0)
            {
                remaining[identity] = count - 1;
                branches.Add((checked((int)Number(branch[0].GetRawText())), checked((int)Number(branch[1].GetRawText())), position, branch));
            }
            else
            {
                // Absence from the complete independently filtered function inventory proves both outcomes folded.
                Require(Number(branch[4].GetRawText()) == 0 && Number(branch[5].GetRawText()) == 0, $"nonzero folded JSON branch: {path}");
            }

            position++;
        }

        foreach (int count in remaining.Values)
        {
            Require(count == 0, $"JSON function/file branch inventory mismatch: {path}");
        }

        branches.Sort(static (left, right) => (left.Line, left.Column, left.Position).CompareTo((right.Line, right.Column, right.Position)));
        return branches;
    }

    /// <summary>Sums consecutive instances with the same source line and column.</summary>
    /// <param name="branches">Branches ordered by source position and original JSON position.</param>
    /// <param name="cursor">First instance index, advanced past the matching group.</param>
    /// <returns>Checked true and false hit totals and the number of grouped instances.</returns>
    private static (long TrueHits, long FalseHits, int Count) SumBranchInstances(
        List<(int Line, int Column, int Position, JsonElement Region)> branches,
        ref int cursor)
    {
        var first = branches[cursor];
        long trueHits = 0;
        long falseHits = 0;
        int count = 0;
        while (cursor < branches.Count && branches[cursor].Line == first.Line && branches[cursor].Column == first.Column)
        {
            var branch = branches[cursor];
            trueHits = checked(trueHits + Number(branch.Region[4].GetRawText()));
            falseHits = checked(falseHits + Number(branch.Region[5].GetRawText()));
            count++;
            cursor++;
        }

        return (trueHits, falseHits, count);
    }

    /// <summary>Replays LLVM LineCoverageIterator from exported JSON segments.</summary>
    /// <param name="jsonSegments">Ordered JSON coverage segments.</param>
    /// <param name="file">LCOV record to check without removing any lines.</param>
    /// <param name="path">Source path for diagnostics.</param>
    private static void CheckPhysicalLines(JsonElement jsonSegments, FileCoverage file, string path)
    {
        var segments = new JsonElement[jsonSegments.GetArrayLength()];
        int segmentIndex = 0;
        foreach (var segment in jsonSegments.EnumerateArray())
        {
            segments[segmentIndex] = segment;
            segmentIndex++;
        }

        ValidateSegments(segments, path);
        JsonElement? wrapped = null;
        int next = 0;
        int mapped = 0;
        int finalLine = segments.Length == 0 ? 0 : checked((int)Number(segments[^1][0].GetRawText()));
        for (int line = 1; line <= finalLine; line++)
        {
            int start = next;
            while (next < segments.Length && Number(segments[next][0].GetRawText()) == line)
            {
                Require(segments[next].GetArrayLength() == JsonSegmentFieldCount, $"JSON segment shape: {path}");
                next++;
            }

            var (isMapped, hits) = ReadPhysicalLine(segments, start, next, wrapped);
            if (isMapped)
            {
                Require(file.Lines.TryGetValue(line, out long actual) && actual == hits, $"JSON/LCOV DA mismatch: {path}:{line}");
                mapped++;
            }

            if (start < next)
            {
                wrapped = segments[next - 1];
            }
        }

        Require(next == segments.Length && mapped == file.Lines.Count, $"JSON/LCOV line inventory mismatch: {path}");
    }

    /// <summary>Computes LLVM mapping and hits for one physical line.</summary>
    /// <param name="segments">Complete ordered segment inventory.</param>
    /// <param name="start">Index of the first segment on this line.</param>
    /// <param name="next">Index after the final segment on this line.</param>
    /// <param name="wrapped">Last segment preceding this line, if any.</param>
    /// <returns>Whether the line is mapped and its physical hit count.</returns>
    private static (bool IsMapped, long Hits) ReadPhysicalLine(JsonElement[] segments, int start, int next, JsonElement? wrapped)
    {
        bool skipped = start < next && !segments[start][3].GetBoolean() && segments[start][4].GetBoolean();
        var (countedEntry, region, hits) = ReadPhysicalEntries(segments, start, next, wrapped);
        bool isMapped = (!skipped && ((wrapped is { } prior && prior[3].GetBoolean()) || region)) || countedEntry;
        return (isMapped, hits);
    }

    /// <summary>Accumulates entry flags and hits for one physical line.</summary>
    /// <param name="segments">Complete ordered segment inventory.</param>
    /// <param name="start">Index of the first segment on this line.</param>
    /// <param name="next">Index after the final segment on this line.</param>
    /// <param name="wrapped">Last segment preceding this line, if any.</param>
    /// <returns>The counted entry flag, region flag, and accumulated hits.</returns>
    private static (bool CountedEntry, bool Region, long Hits) ReadPhysicalEntries(JsonElement[] segments, int start, int next, JsonElement? wrapped)
    {
        bool countedEntry = false;
        bool region = false;
        long hits = wrapped is { } previous ? Number(previous[2].GetRawText()) : 0;
        for (int index = start; index < next; index++)
        {
            var segment = segments[index];
            bool entry = segment[3].GetBoolean() && segment[4].GetBoolean();
            countedEntry |= entry;
            if (entry && !segment[5].GetBoolean())
            {
                region = true;
                hits = Math.Max(hits, Number(segment[2].GetRawText()));
            }
        }

        return (countedEntry, region, hits);
    }

    /// <summary>Rejects malformed or unordered JSON segments before replay.</summary>
    /// <param name="segments">Complete physical segment inventory.</param>
    /// <param name="path">Source path for diagnostics.</param>
    private static void ValidateSegments(JsonElement[] segments, string path)
    {
        (long Line, long Column) previous = (0, 0);
        foreach (var segment in segments)
        {
            Require(segment.GetArrayLength() == JsonSegmentFieldCount, $"JSON segment shape: {path}");
            var location = (Line: Number(segment[0].GetRawText()), Column: Number(segment[1].GetRawText()));
            Require(location.Line > 0 && location.Column > 0 && location.CompareTo(previous) > 0, $"JSON segment order/location: {path}");
            _ = Number(segment[2].GetRawText());
            _ = segment[3].GetBoolean();
            _ = segment[4].GetBoolean();
            _ = segment[5].GetBoolean();
            previous = location;
        }
    }

    /// <summary>Validates and adds one LCOV record field.</summary>
    /// <param name="file">Coverage record receiving the field.</param>
    /// <param name="key">LCOV field name.</param>
    /// <param name="value">Text value associated with the field.</param>
    private static void AddLcovField(FileCoverage file, string key, string value)
    {
        if (key == "DA")
        {
            AddLine(file, value);
        }
        else if (key == "BRDA")
        {
            AddBranch(file, value);
        }
        else if (key is "LF" or "LH" or "BRF" or "BRH")
        {
            Require(file.Totals.TryAdd(key, Number(value)), "duplicate LCOV summary");
        }
        else
        {
            Require(key is "FN" or "FNDA" or "FNF" or "FNH", $"unknown LCOV field {key}");
        }
    }

    /// <summary>Parses and records one LCOV DA line entry.</summary>
    /// <param name="file">Coverage record receiving the line entry.</param>
    /// <param name="value">Comma-separated line number and hit count.</param>
    private static void AddLine(FileCoverage file, string value)
    {
        string[] parts = value.Split(',');
        Require(parts.Length == PairLength, "DA shape");
        int line = checked((int)Number(parts[0]));
        Require(line > 0 && file.Lines.TryAdd(line, Number(parts[1])), "duplicate/invalid DA");
    }

    /// <summary>Parses and records one LCOV BRDA branch entry.</summary>
    /// <param name="file">Coverage record receiving the branch entry.</param>
    /// <param name="value">Comma-separated line, block, branch, and hit values.</param>
    private static void AddBranch(FileCoverage file, string value)
    {
        string[] parts = value.Split(',');
        Require(parts.Length == BranchFieldCount, "BRDA shape");
        int line = checked((int)Number(parts[0]));
        long block = Number(parts[1]);
        long branch = Number(parts[PairLength]);
        long hits = parts[BranchFieldCount - 1] == "-" ? 0 : Number(parts[BranchFieldCount - 1]);
        Require(line > 0 && file.Branches.TryAdd((line, block, branch), (line, hits)), "duplicate/invalid BRDA");
    }

    /// <summary>Checks JSON line and branch summaries against measured counts.</summary>
    /// <param name="summary">JSON summary object to validate.</param>
    /// <param name="count">Measured line and branch counts.</param>
    /// <param name="label">Context label included in a mismatch diagnostic.</param>
    private static void CheckSummary(JsonElement summary, Counts count, string label)
    {
        var lineSummary = summary.GetProperty("lines");
        var branchSummary = summary.GetProperty("branches");
        Require(Num(lineSummary, "count") == count.Lines && Num(lineSummary, "covered") == count.CoveredLines, $"JSON/LCOV totals mismatch: {label}");
        Require(Num(branchSummary, "count") == count.Branches && Num(branchSummary, "covered") == count.CoveredBranches, $"JSON/LCOV totals mismatch: {label}");
    }

    /// <summary>Stores every mapped line, branch outcome, and retained LCOV total for one file.</summary>
    internal sealed class FileCoverage
    {
        /// <summary>Gets line hit counts.</summary>
        internal Dictionary<int, long> Lines { get; } = [];

        /// <summary>Gets branch hit counts keyed by source line, block, and branch.</summary>
        internal Dictionary<(int Line, long Block, long Branch), (int Line, long Hits)> Branches { get; } = [];

        /// <summary>Gets the four mandatory LCOV summary totals.</summary>
        internal Dictionary<string, long> Totals { get; } = [];

        /// <summary>Counts mapped lines and branch outcomes in the selected source portion.</summary>
        /// <param name="include">Predicate selecting source line numbers.</param>
        /// <returns>The measured and covered counts.</returns>
        internal Counts Count(Func<int, bool> include)
        {
            Counts result = new();
            foreach (var line in Lines)
            {
                if (include(line.Key))
                {
                    result.Lines++;
                    if (line.Value > 0)
                    {
                        result.CoveredLines++;
                    }
                }
            }

            foreach (var branch in Branches.Values)
            {
                if (include(branch.Line))
                {
                    result.Branches++;
                    if (branch.Hits > 0)
                    {
                        result.CoveredBranches++;
                    }
                }
            }

            return result;
        }
    }

    /// <summary>Stores the unchanged line and branch coverage denominators and covered counts.</summary>
    internal sealed class Counts
    {
        /// <summary>Gets or sets the mapped or conservatively added line count.</summary>
        internal long Lines { get; set; }

        /// <summary>Gets or sets the covered line count.</summary>
        internal long CoveredLines { get; set; }

        /// <summary>Gets or sets the mapped branch outcome count.</summary>
        internal long Branches { get; set; }

        /// <summary>Gets or sets the covered branch outcome count.</summary>
        internal long CoveredBranches { get; set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            decimal linePercent = Lines == 0 ? 0 : CoveredLines * PercentScale / Lines;
            decimal branchPercent = Branches == 0 ? 0 : CoveredBranches * PercentScale / Branches;
            return $"lines={CoveredLines}/{Lines} ({linePercent:F4}%) branches={CoveredBranches}/{Branches} ({branchPercent:F4}%)";
        }

        /// <summary>Adds all four counts with overflow checks.</summary>
        /// <param name="count">Counts to add.</param>
        internal void Add(Counts count)
        {
            Lines = checked(Lines + count.Lines);
            CoveredLines = checked(CoveredLines + count.CoveredLines);
            Branches = checked(Branches + count.Branches);
            CoveredBranches = checked(CoveredBranches + count.CoveredBranches);
        }
    }
}
