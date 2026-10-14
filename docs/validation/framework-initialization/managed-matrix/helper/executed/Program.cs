// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace FrameworkInitializationCompletionLedger;

/// <summary>Validates distinct actual source phases before exclusively publishing their bounded completion aggregate.</summary>
internal static class Program
{
    /// <summary>The original frozen stopped matrix.</summary>
    private const string OriginalMatrix = "artifacts/framework-initialization-full-matrix-final/matrix.json";

    /// <summary>The separately executed SDK11-only resume.</summary>
    private const string ResumeMatrix = "artifacts/framework-initialization-sdk11-resume/matrix.json";

    /// <summary>The exact completed original receipt captured for this helper.</summary>
    private const string OriginalMatrixSha = "4daf2ca0633d61f51a7dd2e9904137cbbdfd12288e54bf89c4b11fd26d979ae9";

    /// <summary>The exact completed scoped resume receipt captured for this helper.</summary>
    private const string ResumeMatrixSha = "03ee9d122a61a8369dab8e5dde15b3af6cbaba6069fc85da901f459eda060661";

    /// <summary>The frozen one-LF source-only repair.</summary>
    private const string RepairStage = "artifacts/framework-initialization-sdk-net11-trivia-repair-stage";

    /// <summary>The sole allowed differing source input.</summary>
    private const string Fixture = "tests/RPF.Sdk.Tests/FrameworkInitializationCompilerTests.cs";

    /// <summary>The exact original source fixture hash.</summary>
    private const string OriginalFixtureSha = "159d02c2b02f8c4c01bbecfcc2d98251d025d17a06a81708394af6e9ea8e8071";

    /// <summary>The exact proposed source fixture hash.</summary>
    private const string ProposedFixtureSha = "06877dde3ad12815f5c304a3ba7cbe1b51453c16209e40f4fb256ab560be2ec6";

    /// <summary>The frozen repair manifest hash.</summary>
    private const string RepairManifestSha = "99f513aa44deab6889fa012680429bc14ee3c79ddb483a84ab66d5f4ced634ee";

    /// <summary>The exclusively created aggregate output path.</summary>
    private const string Output = "artifacts/framework-initialization-explicit-execution/managed-completion-ledger.json";

    /// <summary>The actually expected passing build count across both source phases.</summary>
    private const int ExpectedBuilds = 22;

    /// <summary>The actually expected passing test execution count across both source phases.</summary>
    private const int ExpectedTests = 18;

    /// <summary>The sum of the actual passing test counts, never inferred from absent runs.</summary>
    private const int ExpectedCases = 4902;

    /// <summary>The actual runner boundary, distinct from sample and documentation inputs.</summary>
    private const string SourceBoundary = "Actual runner roots src/tests/tools/scripts/schema/native/build plus root build inputs; " +
        "excludes bin/obj/artifacts/target/.git. Samples/docs are outside this managed matrix snapshot.";

    /// <summary>Identifies source trees captured by the actual runner, excluding generated/runtime outputs.</summary>
    private static readonly string[] SourceDirectories = ["src", "tests", "tools", "scripts", "schema", "native", "build"];

    /// <summary>The actual runner's excluded nested source folders.</summary>
    private static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "artifacts", "target", ".git",
    };

    /// <summary>The actual runner's root build inputs.</summary>
    private static readonly HashSet<string> RootInputs = new(StringComparer.OrdinalIgnoreCase)
    {
        "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", ".editorconfig", "NuGet.Config",
    };

    /// <summary>Parses only the exact actual stdout footer protocol, with a bounded regex deadline.</summary>
    private static readonly Regex FooterCounts = new(
        @"^\s*(?:(?<buildCount>\d+) (?<buildKind>Warning|Error)\(s\)|(?<testKind>total|failed|succeeded|skipped):\s*(?<testCount>\d+))\s*$",
        RegexOptions.Multiline | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking,
        TimeSpan.FromSeconds(1));

    /// <summary>Finds actual emitted diagnostic codes without treating duplicate compiler/footer rendering as separate errors.</summary>
    private static readonly Regex ErrorCodes = new(
        @": error (?<code>[A-Z]+\d+):",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking,
        TimeSpan.FromSeconds(1));

    /// <summary>Requires one repository root; refuses incomplete receipts and writes nothing until every guard passes.</summary>
    /// <param name="args">The absolute repository root.</param>
    /// <returns>Zero only after exclusively writing a verified aggregate; one on rejection.</returns>
    public static int Main(string[] args)
    {
        try
        {
            Require(args.Length == 1, "Supply exactly one absolute repository root.");
            var repository = Path.GetFullPath(args[0]);
            var original = ReadReceipt(repository, OriginalMatrix);
            var resume = ReadReceipt(repository, ResumeMatrix);
            Require(Hash(original.Bytes) == OriginalMatrixSha && Hash(resume.Bytes) == ResumeMatrixSha, "Actual phase receipt differs from the frozen admitted input.");
            ValidateReceiptStatus(original.Data, resume.Data);
            var gate = Text(original.Data, "gateRoot");
            Require(gate == Text(resume.Data, "gateRoot"), "The actual source phases use different gates.");
            var repair = ValidateRepair(repository);
            ValidateSources(gate, original.Data, resume.Data);
            var successful = ValidateRuns(original, resume);
            var ledger = CreateLedger(original, resume, repair, successful);
            ValidateSources(gate, original.Data, resume.Data);
            _ = ValidateRuns(original, resume);
            Require(File.ReadAllBytes(original.Path).AsSpan().SequenceEqual(original.Bytes), "Original receipt changed during verification.");
            Require(File.ReadAllBytes(resume.Path).AsSpan().SequenceEqual(resume.Bytes), "Resume receipt changed during verification.");
            var output = Path.Combine(repository, Output);
            using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new Utf8JsonWriter(stream, new() { Indented = true });
            ledger.WriteTo(writer);
            writer.Flush();
            Console.WriteLine(output);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    /// <summary>Reads an immutable raw receipt snapshot without generic object serialization.</summary>
    /// <param name="repository">The repository root.</param>
    /// <param name="relative">The actual receipt path.</param>
    /// <returns>The exact path, byte snapshot and parsed object.</returns>
    private static Receipt ReadReceipt(string repository, string relative)
    {
        var file = Path.Combine(repository, relative);
        var bytes = File.ReadAllBytes(file);
        return new(file, bytes, JsonNode.Parse(bytes) as JsonObject ?? throw new InvalidDataException("Expected a receipt object."));
    }

    /// <summary>Rejects a running/failed resume and preserves the original matrix's failed status.</summary>
    /// <param name="original">The stopped original matrix.</param>
    /// <param name="resume">The complete scoped resume.</param>
    private static void ValidateReceiptStatus(JsonObject original, JsonObject resume)
    {
        Require(Text(original, "status") == "StoppedOnFailure", "Original historical matrix must remain stopped on failure.");
        Require(Text(resume, "status") == "AllFreshStrictBuildsAndTestsPassed", "SDK11 resume is incomplete or failed; retry only after actual completion.");
        Require(Number(resume, "actualRuns") == 2 && Flag(resume, "sourceUnchangedAcrossMatrix"), "Resume did not guard exactly two fresh runs.");
        Require(Array(original, "runs").Count == 39 && Array(resume, "runs").Count == 2, "Unexpected original/resume operation count.");
        Require(DateTimeOffset.Parse(Text(original, "finishedUtc"), CultureInfo.InvariantCulture) <=
            DateTimeOffset.Parse(Text(resume, "startedUtc"), CultureInfo.InvariantCulture), "The resume did not follow the original stopped phase.");
    }

    /// <summary>Verifies the frozen exact one-LF repair bytes and manifest before accepting any source drift.</summary>
    /// <param name="repository">The repository root.</param>
    /// <returns>The exact repair manifest identity.</returns>
    private static JsonObject ValidateRepair(string repository)
    {
        var manifest = ReadReceipt(repository, RepairStage + "/manifest.json");
        Require(Hash(manifest.Bytes) == RepairManifestSha, "Frozen repair manifest changed.");
        var before = File.ReadAllBytes(Path.Combine(repository, RepairStage, "original", Fixture));
        var after = File.ReadAllBytes(Path.Combine(repository, RepairStage, "proposed", Fixture));
        Require(Hash(before) == OriginalFixtureSha && Hash(after) == ProposedFixtureSha, "Repair fixture guard mismatch.");
        Require(after.Length == before.Length + 1, "Repair must insert exactly one byte.");
        var index = 0;
        while (index < before.Length && before[index] == after[index])
        {
            index++;
        }

        Require(after[index] == (byte)'\n' && before.AsSpan(index).SequenceEqual(after.AsSpan(index + 1)), "The sole inserted byte is not the reviewed LF.");
        return Identity(manifest);
    }

    /// <summary>Requires identical complete source maps except the reviewed fixture and checks every current input.</summary>
    /// <param name="gate">The actual guarded gate source root.</param>
    /// <param name="original">The original receipt.</param>
    /// <param name="resume">The fresh resume.</param>
    private static void ValidateSources(string gate, JsonObject original, JsonObject resume)
    {
        var before = Object(original, "sourceHashes");
        var after = Object(resume, "sourceHashes");
        Require(before.Count == after.Count && before.Count != 0, "Source map membership changed.");
        Require(SnapshotDigest(before) == Text(original, "initialSourceSnapshotSha256") &&
            SnapshotDigest(after) == Text(resume, "initialSourceSnapshotSha256"), "Recorded source snapshot digest mismatch.");
        foreach (var entry in before)
        {
            var oldGuard = entry.Value as JsonObject ?? throw new InvalidDataException("Missing original source guard.");
            var newGuard = after[entry.Key] as JsonObject ?? throw new InvalidDataException("Missing resume source guard.");
            if (entry.Key == Fixture)
            {
                Require(Text(oldGuard, "sha256") == OriginalFixtureSha && Text(newGuard, "sha256") == ProposedFixtureSha &&
                    Long(newGuard, "bytes") == Long(oldGuard, "bytes") + 1, "Unexpected fixture source transition.");
            }
            else
            {
                Require(JsonNode.DeepEquals(oldGuard, newGuard), "Unreviewed source change: " + entry.Key);
            }

            VerifyFile(Path.Combine(gate, entry.Key), newGuard);
        }

        Require(before.ContainsKey(Fixture), "The repaired fixture was not an original source input.");
        ValidateSourceMembership(gate, after);
    }

    /// <summary>Recomputes the existing receipt source digest protocol from sorted exact guards.</summary>
    /// <param name="map">The actual guarded source map.</param>
    /// <returns>The exact SHA256 protocol digest.</returns>
    private static string SnapshotDigest(JsonObject map)
    {
        var sorted = new SortedDictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var entry in map)
        {
            sorted.Add(entry.Key, entry.Value as JsonObject ?? throw new InvalidDataException("Missing source identity."));
        }

        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in sorted)
        {
            digest.AppendData(Encoding.UTF8.GetBytes(entry.Key + "\n" + Text(entry.Value, "sha256") + "\n" +
                Long(entry.Value, "bytes").ToString(CultureInfo.InvariantCulture) + "\n"));
        }

        return Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>Checks additions/removals within the actual runner's source capture boundary.</summary>
    /// <param name="gate">The source root.</param>
    /// <param name="expected">The resume source identities.</param>
    private static void ValidateSourceMembership(string gate, JsonObject expected)
    {
        var observed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in SourceDirectories)
        {
            var directory = Path.Combine(gate, name);
            if (Directory.Exists(directory))
            {
                CollectSourcePaths(gate, directory, observed);
            }
        }

        foreach (var file in Directory.EnumerateFiles(gate))
        {
            var name = Path.GetFileName(file);
            if (RootInputs.Contains(name) || name.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            {
                observed.Add(name);
            }
        }

        Require(observed.Count == expected.Count, "Current source boundary membership changed.");
        foreach (var entry in expected)
        {
            Require(observed.Contains(entry.Key), "Current source path membership differs: " + entry.Key);
        }
    }

    /// <summary>Collects genuine source paths while rejecting unreviewed links.</summary>
    /// <param name="gate">The source root.</param>
    /// <param name="directory">The current included directory.</param>
    /// <param name="paths">The actual normalized paths.</param>
    private static void CollectSourcePaths(string gate, string directory, HashSet<string> paths)
    {
        Require((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0, "Linked source directory was not admitted.");
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            Require((File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0, "Linked source file was not admitted.");
            paths.Add(Path.GetRelativePath(gate, file).Replace(Path.DirectorySeparatorChar, '/'));
        }

        foreach (var child in Directory.EnumerateDirectories(directory))
        {
            if (!ExcludedDirectories.Contains(Path.GetFileName(child)))
            {
                CollectSourcePaths(gate, child, paths);
            }
        }
    }

    /// <summary>Checks the exact expected operation sequence and independently verified actual counts.</summary>
    /// <param name="original">The original immutable receipt.</param>
    /// <param name="resume">The immutable resume receipt.</param>
    /// <returns>The compact references to all genuine successful operations.</returns>
    private static JsonArray ValidateRuns(Receipt original, Receipt resume)
    {
        var expected = ExpectedOperations();
        var result = new JsonArray();
        var oldRuns = Array(original.Data, "runs");
        for (var index = 0; index < 38; index++)
        {
            var run = oldRuns[index] as JsonObject ?? throw new InvalidDataException("Invalid original run.");
            ValidateRun(original, run, expected[index], true);
            result.Add(CompactRun(original, run, index));
        }

        var failed = oldRuns[38] as JsonObject ?? throw new InvalidDataException("Missing original failed SDK11 build.");
        ValidateRun(original, failed, expected[38], false);
        var newRuns = Array(resume.Data, "runs");
        for (var index = 0; index < 2; index++)
        {
            var run = newRuns[index] as JsonObject ?? throw new InvalidDataException("Invalid resume run.");
            ValidateRun(resume, run, expected[index + 38], true);
            result.Add(CompactRun(resume, run, index));
        }

        return result;
    }

    /// <summary>Defines the executed suite scope, including four build-only platform checks.</summary>
    /// <returns>The exact forty expected successful operation roles.</returns>
    private static List<Step> ExpectedOperations()
    {
        var result = new List<Step>();
        foreach (var framework in new[] { "net8.0", "net9.0", "net10.0", "net11.0" })
        {
            AddPair(result, framework, "tests/RPF.Presentation.Tests", 881);
            AddPair(result, framework, "tests/RPF.Media.Tests", 62);
            AddPair(result, framework, "tests/RPF.Wpf.Skia.Tests", 148);
            AddPair(result, framework, "tests/RPF.Viewport.Rust.Tests", 20);
            result.Add(new("build", framework, "src/RPF.Platform.Rust", 0));
        }

        AddPair(result, "net10.0", "tests/RPF.Sdk.Tests", 229);
        AddPair(result, "net11.0", "tests/RPF.Sdk.Tests", 229);
        return result;
    }

    /// <summary>Adds only an actual build/test role pair.</summary>
    /// <param name="steps">The expected operation list.</param>
    /// <param name="framework">The target framework.</param>
    /// <param name="project">The real project path.</param>
    /// <param name="count">The exact actual suite count.</param>
    private static void AddPair(List<Step> steps, string framework, string project, int count)
    {
        steps.Add(new("build", framework, project, 0));
        steps.Add(new("test", framework, project, count));
    }

    /// <summary>Verifies fresh source admission, complete raw logs and successful or narrowly failed actual outcomes.</summary>
    /// <param name="receipt">The retained actual receipt.</param>
    /// <param name="run">The actual operation.</param>
    /// <param name="expected">The expected role and count.</param>
    /// <param name="passed">Whether this is one of the admitted successes.</param>
    private static void ValidateRun(Receipt receipt, JsonObject run, Step expected, bool passed)
    {
        Require(Text(run, "kind") == expected.Kind && Text(run, "framework") == expected.Framework && Text(run, "project") == expected.Project,
            "Actual operation role/order differs from the expected matrix.");
        Require(!Flag(run, "reusedExecution") && !Flag(run, "timedOut") && run["processCollectionFailure"] is null, "Actual execution was reused, timed out or incompletely collected.");
        Require(Flag(run, "sourceVerifiedBefore") && Flag(run, "sourceVerifiedAfter") && Flag(run, "dotnetVerifiedAfter"), "Actual execution lacked source/dotnet guards.");
        var digest = Text(receipt.Data, "initialSourceSnapshotSha256");
        Require(Text(run, "sourceSnapshotSha256Before") == digest && Text(run, "sourceSnapshotSha256After") == digest, "Run source phase digest changed.");
        var stdout = VerifyLog(Object(run, "stdout"));
        _ = VerifyLog(Object(run, "stderr"));
        var counts = ParseCounts(stdout, expected.Kind);
        Require(JsonNode.DeepEquals(counts, Object(run, "counts")), "Recorded counts differ from actual raw stdout footer.");
        if (!passed)
        {
            ValidateOriginalFailure(run, stdout, counts);
            return;
        }

        Require(Number(run, "exitCode") == 0 && Flag(run, "actualExitAndCountsPassed"), "Actual successful execution did not exit zero.");
        ValidateSuccessfulCounts(run, counts, expected);
    }

    /// <summary>Requires the sole original failure to be the real SDK11 blank-line diagnostic.</summary>
    /// <param name="run">The last original SDK11 build.</param>
    /// <param name="stdout">The actual complete stdout.</param>
    /// <param name="counts">The actual parsed footer.</param>
    private static void ValidateOriginalFailure(JsonObject run, string stdout, JsonObject counts)
    {
        Require(Number(run, "exitCode") == 1 && !counts.ContainsKey("buildSucceededMarker") &&
            Number(counts, "warnings") == 0 && Number(counts, "errors") == 1, "Unexpected original failed-build outcome.");
        var diagnostics = ErrorCodes.Matches(stdout);
        Require(diagnostics.Count != 0, "Original SDK11 failure has no actual diagnostic.");
        foreach (Match diagnostic in diagnostics)
        {
            Require(diagnostic.Groups["code"].Value == "SST1513", "Original failure includes another diagnostic.");
        }

        Require(stdout.Contains("FrameworkInitializationCompilerTests.cs(223,13): error SST1513: Add a blank line after the closing brace", StringComparison.Ordinal),
            "Original failure does not match the reviewed fixture location and diagnostic.");
    }

    /// <summary>Rejects warnings, skips, absent counts and mismatched test expectations.</summary>
    /// <param name="run">The actual operation.</param>
    /// <param name="counts">The actual independently parsed counts.</param>
    /// <param name="expected">The expected actual role.</param>
    private static void ValidateSuccessfulCounts(JsonObject run, JsonObject counts, Step expected)
    {
        if (expected.Kind == "build")
        {
            Require(Flag(counts, "buildSucceededMarker") && Number(counts, "warnings") == 0 && Number(counts, "errors") == 0,
                "Actual successful build was not strict zero-warning/error.");
            return;
        }

        Require(Number(run, "expectedCount") == expected.Count && Flag(counts, "testPassedMarker") && Number(counts, "total") == expected.Count &&
            Number(counts, "succeeded") == expected.Count && Number(counts, "failed") == 0 && Number(counts, "skipped") == 0, "Actual test counts differ or include a failure/skip.");
        Require(Flag(run, "runtimeBundleUnchangedAfterTest") && JsonNode.DeepEquals(run["runtimeBundleBefore"], run["runtimeBundleAfter"]),
            "Actual test runtime bundle changed.");
    }

    /// <summary>Verifies actual log hash, length and complete bounded capture before reading its footer.</summary>
    /// <param name="guard">The actual stdout or stderr capture record.</param>
    /// <returns>The exact retained UTF8 text.</returns>
    private static string VerifyLog(JsonObject guard)
    {
        Require(!Flag(guard, "clipped") && Flag(guard, "captureCompleted"), "Raw log was clipped or incompletely drained.");
        Require(Long(guard, "bytes") == Long(guard, "observedBytes") && Long(guard, "bytes") == Long(guard, "retainedBytes"), "Raw capture lengths differ.");
        var bytes = File.ReadAllBytes(Text(guard, "path"));
        Require(bytes.LongLength == Long(guard, "bytes") && Hash(bytes) == Text(guard, "sha256"), "Raw log hash/length changed.");
        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>Parses only real footer markers and counters rather than trusting reported pass booleans.</summary>
    /// <param name="stdout">The actual captured stdout.</param>
    /// <param name="kind">The build or test role.</param>
    /// <returns>The actual footer object.</returns>
    private static JsonObject ParseCounts(string stdout, string kind)
    {
        var result = new JsonObject();
        var marker = kind == "build" ? "Build succeeded." : "Test run summary: Passed! - ";
        if (stdout.Contains(marker, StringComparison.Ordinal))
        {
            result[kind == "build" ? "buildSucceededMarker" : "testPassedMarker"] = true;
        }

        foreach (Match match in FooterCounts.Matches(stdout))
        {
            var isBuild = match.Groups["buildKind"].Success;
            if (isBuild != (kind == "build"))
            {
                continue;
            }

            var key = isBuild ? match.Groups["buildKind"].Value.ToLowerInvariant() + "s" : match.Groups["testKind"].Value;
            var value = isBuild ? match.Groups["buildCount"].Value : match.Groups["testCount"].Value;
            Require(!result.ContainsKey(key), "Actual footer counter occurs more than once.");
            result[key] = int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
        }

        return result;
    }

    /// <summary>Preserves successful operation references while leaving full binary and command receipts in their original files.</summary>
    /// <param name="receipt">The exact actual phase receipt.</param>
    /// <param name="run">The genuine successful operation.</param>
    /// <param name="index">Its zero-based original receipt index.</param>
    /// <returns>The compact operation identity.</returns>
    private static JsonObject CompactRun(Receipt receipt, JsonObject run, int index) => new()
    {
        ["receiptPath"] = receipt.Path,
        ["receiptSha256"] = Hash(receipt.Bytes),
        ["receiptRunIndex"] = index,
        ["kind"] = run["kind"]!.DeepClone(),
        ["framework"] = run["framework"]!.DeepClone(),
        ["project"] = run["project"]!.DeepClone(),
        ["counts"] = run["counts"]!.DeepClone(),
        ["sourceSnapshotSha256"] = run["sourceSnapshotSha256Before"]!.DeepClone(),
        ["stdout"] = run["stdout"]!.DeepClone(),
        ["stderr"] = run["stderr"]!.DeepClone(),
    };

    /// <summary>Aggregates only verified real successes, without relabeling the original failed phase.</summary>
    /// <param name="original">The original stopped matrix.</param>
    /// <param name="resume">The fresh SDK11-only completion.</param>
    /// <param name="repair">The exact one-LF repair identity.</param>
    /// <param name="runs">The genuine passing operation references.</param>
    /// <returns>The new aggregate object ready for exclusive writing.</returns>
    private static JsonObject CreateLedger(Receipt original, Receipt resume, JsonObject repair, JsonArray runs)
    {
        var builds = 0;
        var tests = 0;
        var cases = 0;
        foreach (var node in runs)
        {
            var run = node as JsonObject ?? throw new InvalidDataException("Invalid verified operation.");
            if (Text(run, "kind") == "build")
            {
                builds++;
            }
            else
            {
                tests++;
                cases += Number(Object(run, "counts"), "succeeded");
            }
        }

        Require(builds == ExpectedBuilds && tests == ExpectedTests && cases == ExpectedCases, "Actual aggregate counts differ from the completed scope.");
        return new()
        {
            ["schema"] = "rpf-managed-guarded-completion-v1",
            ["status"] = "CompletedWithGuardedOneLFTestFixtureRepair",
            ["generatedUtc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            ["originalMatrix"] = Identity(original),
            ["resumeMatrix"] = Identity(resume),
            ["repairManifest"] = repair,
            ["originalMatrixStatus"] = original.Data["status"]!.DeepClone(),
            ["resumeMatrixStatus"] = resume.Data["status"]!.DeepClone(),
            ["originalFailedRunIndex"] = 38,
            ["originalFailedRunRetained"] = true,
            ["allOriginalMatrixRunsPassed"] = false,
            ["originalMatrixExecutedExactCurrentAllFiles"] = false,
            ["onlySourceChange"] = Fixture,
            ["originalFixtureSha256"] = OriginalFixtureSha,
            ["resumedFixtureSha256"] = ProposedFixtureSha,
            ["sourceInputCount"] = Object(resume.Data, "sourceHashes").Count,
            ["originalSourceSnapshotSha256"] = original.Data["initialSourceSnapshotSha256"]!.DeepClone(),
            ["resumeSourceSnapshotSha256"] = resume.Data["initialSourceSnapshotSha256"]!.DeepClone(),
            ["allOtherSourceInputsIdenticalAndCurrentVerified"] = true,
            ["sourceBoundary"] = SourceBoundary,
            ["passedStrictBuilds"] = builds,
            ["actualTestExecutions"] = tests,
            ["passedCases"] = cases,
            ["failedCasesInAdmittedTestRuns"] = 0,
            ["skippedCasesInAdmittedTestRuns"] = 0,
            ["runtimeAndCommandAttribution"] = "Full actual commands and original binary identities remain in the two hash-guarded phase receipts; no newer binary is substituted.",
            ["successfulRuns"] = runs,
        };
    }

    /// <summary>Produces an exact raw input receipt identity.</summary>
    /// <param name="receipt">The frozen byte snapshot.</param>
    /// <returns>The actual input hash and byte length.</returns>
    private static JsonObject Identity(Receipt receipt) => new()
    {
        ["path"] = receipt.Path,
        ["sha256"] = Hash(receipt.Bytes),
        ["bytes"] = receipt.Bytes.LongLength,
    };

    /// <summary>Verifies the current exact bytes of one recorded source input.</summary>
    /// <param name="file">The actual source path.</param>
    /// <param name="guard">The admitted source hash and length.</param>
    private static void VerifyFile(string file, JsonObject guard)
    {
        var bytes = File.ReadAllBytes(file);
        Require(bytes.LongLength == Long(guard, "bytes") && Hash(bytes) == Text(guard, "sha256"), "Current source differs: " + file);
    }

    /// <summary>Computes a genuine byte hash.</summary>
    /// <param name="bytes">The exact bytes.</param>
    /// <returns>The lower-case SHA256.</returns>
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>Requires an actual JSON object.</summary>
    /// <param name="value">The containing object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The actual object.</returns>
    private static JsonObject Object(JsonObject value, string name) => value[name] as JsonObject ?? throw new InvalidDataException("Missing object: " + name);

    /// <summary>Requires an actual JSON array.</summary>
    /// <param name="value">The containing object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The actual array.</returns>
    private static JsonArray Array(JsonObject value, string name) => value[name] as JsonArray ?? throw new InvalidDataException("Missing array: " + name);

    /// <summary>Requires an actual JSON string.</summary>
    /// <param name="value">The containing object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The actual string.</returns>
    private static string Text(JsonObject value, string name) => (string?)value[name] ?? throw new InvalidDataException("Missing string: " + name);

    /// <summary>Requires an actual JSON integer.</summary>
    /// <param name="value">The containing object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The actual integer.</returns>
    private static int Number(JsonObject value, string name) => (int?)value[name] ?? throw new InvalidDataException("Missing integer: " + name);

    /// <summary>Requires an actual JSON byte count.</summary>
    /// <param name="value">The containing object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The actual byte count.</returns>
    private static long Long(JsonObject value, string name) => (long?)value[name] ?? throw new InvalidDataException("Missing byte count: " + name);

    /// <summary>Requires an actual JSON boolean.</summary>
    /// <param name="value">The containing object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The actual boolean.</returns>
    private static bool Flag(JsonObject value, string name) => (bool?)value[name] ?? throw new InvalidDataException("Missing boolean: " + name);

    /// <summary>Rejects an unmet real input condition.</summary>
    /// <param name="condition">The independently verified condition.</param>
    /// <param name="message">The concrete rejection.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }

    /// <summary>Retains only the immutable actual input bytes and their parsed tree.</summary>
    /// <param name="Path">The exact input receipt path.</param>
    /// <param name="Bytes">The frozen receipt byte snapshot.</param>
    /// <param name="Data">The parsed actual receipt.</param>
    private sealed record Receipt(string Path, byte[] Bytes, JsonObject Data);

    /// <summary>Describes one independently required actual operation role.</summary>
    /// <param name="Kind">The actual build or test kind.</param>
    /// <param name="Framework">The exact target framework.</param>
    /// <param name="Project">The actual project path.</param>
    /// <param name="Count">The actual expected suite count, or zero for a build.</param>
    private sealed record Step(string Kind, string Framework, string Project, int Count);
}
