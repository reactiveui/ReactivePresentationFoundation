using System.Text.Json.Nodes;

namespace SDKVerification;

internal sealed record NativeCase(string Id, string Code, string Rid, string Notices, bool Engines = true, bool Dependency = false);

internal static class NativeCases
{
    internal static async Task RunAsync(RunContext context, string[] args)
    {
        var missing = Path.Combine(context.Output, "missing-native-root");
        var absentNotices = Path.Combine(context.Output, "missing-notices-root");
        var emptyNotices = Path.Combine(context.Output, "empty-notices-root");
        var actualLicense = PrepareNegativeNotices(context);
        Directory.CreateDirectory(emptyNotices);
        NativeCase[] definitions =
        [
            new("native-no-rid", "RPF0100", "", actualLicense),
            new("native-unsupported-rid", "RPF0100", "linux-riscv64", actualLicense),
            new("native-no-notices", "RPF0101", "linux-x64", absentNotices),
            new("native-empty-notices", "RPF0101", "linux-x64", emptyNotices),
            new("native-missing-engine", "RPF0102", "linux-x64", actualLicense),
            new("native-missing-dependency", "RPF0103", "linux-x64", actualLicense, Engines: false, Dependency: true),
        ];
        foreach (var definition in definitions)
        {
            await NegativeAsync(context, missing, definition).ConfigureAwait(false);
        }

        await AdapterNegativeAsync(context, "RPF.Media.Rust", missing).ConfigureAwait(false);
        await AdapterNegativeAsync(context, "RPF.Viewport.Rust", missing).ConfigureAwait(false);
        context.Receipt["positiveNativeInputRequested"] = args.Length >= 6;
        if (args.Length >= 6)
        {
            string[] dependencies = args.Length == 7 ? ReadDependencies(context, args[6]) : [];
            await PositiveAsync(context, args[3], args[4], args[5], dependencies).ConfigureAwait(false);
        }
        else
        {
            context.Receipt["positiveNativeInputStatus"] = "NotRequestedNoActualBundleSupplied";
        }
    }

    private static string PrepareNegativeNotices(RunContext context)
    {
        var directory = Path.Combine(context.Output, "negative-target-prerequisite-notices");
        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, "LICENSE.actual-repository.txt");
        var original = Path.Combine(context.Source, "LICENSE");
        File.Copy(original, target, overwrite: false);
        Program.Require(Program.Hash(original) == Program.Hash(target), "Actual negative prerequisite license copy changed.");
        context.Receipt["negativeNoticePrerequisite"] = new JsonObject
        {
            ["source"] = Program.Identity(original),
            ["copy"] = Program.Identity(target),
            ["scope"] = "Exact repository MIT text only to reach later negative targets; not configuration-specific engine notices, a positive payload or license certification.",
        };
        return directory;
    }

    private static async Task NegativeAsync(RunContext context, string missing, NativeCase definition)
    {
        var properties = SDKCases.Properties(new EvaluationCase(definition.Id, "Exe"));
        properties["RuntimeIdentifier"] = definition.Rid;
        properties["RPFOptionalNativeAssetsRoot"] = missing;
        properties["RPFOptionalNativeNoticesRoot"] = definition.Notices;
        properties["RPFEnableMedia"] = definition.Engines ? "true" : "false";
        properties["RPFEnableViewport3D"] = definition.Engines ? "true" : "false";
        var dependency = definition.Dependency ? Path.Combine(context.Output, "missing-dependency.so") : null;
        var project = SDKCases.Consumer(context, definition.Id, properties, dependency is null ? null : [dependency]);
        var result = await ProcessRunner.RunAsync(context, definition.Id,
            ["msbuild", project, "-nologo", "-verbosity:quiet", "-target:RPFValidateOptionalNativeAssets"]).ConfigureAwait(false);
        CheckError(result, definition.Code);
        result.Record["consumer"] = Program.Identity(project);
        context.Passed(result);
    }

    private static async Task AdapterNegativeAsync(RunContext context, string adapter, string missing)
    {
        var project = Path.Combine(context.Source, "src", adapter, adapter + ".csproj");
        var id = adapter == "RPF.Media.Rust" ? "media-pack-missing-engine" : "viewport-pack-missing-engine";
        var result = await ProcessRunner.RunAsync(context, id,
            ["msbuild", project, "-nologo", "-verbosity:quiet", "-target:RequireOptionalNativeInputs", "-property:TargetFramework=net10.0", "-property:RPFOptionalNativeAssetsRoot=" + missing]).ConfigureAwait(false);
        CheckError(result, "RPF0104");
        result.Record["actualAdapterProject"] = Program.Identity(project);
        context.Passed(result);
    }

    private static void CheckError(ProcessResult result, string code)
    {
        var output = result.Stdout + result.Stderr;
        Program.Require(result.ExitCode != 0, $"Expected actual rejection {code}, but target succeeded.");
        Program.Require(output.Contains("error " + code + ":", StringComparison.Ordinal), $"Actual expected diagnostic {code} absent.");
        result.Record["expectedDiagnostic"] = code;
        result.Record["scope"] = "Actual target rejection; nonzero exit is required, not a passing build.";
    }

    private static async Task PositiveAsync(RunContext context, string nativeRoot, string noticesRoot, string rid, string[] dependencies)
    {
        nativeRoot = Path.GetFullPath(nativeRoot);
        noticesRoot = Path.GetFullPath(noticesRoot);
        Program.Require(Directory.Exists(nativeRoot) && Directory.Exists(noticesRoot), "Positive check requires an actual supplied bundle and notices.");
        var properties = SDKCases.Properties(new EvaluationCase("actual-native-input", "Exe"));
        properties["RuntimeIdentifier"] = rid;
        properties["RPFOptionalNativeAssetsRoot"] = nativeRoot;
        properties["RPFOptionalNativeNoticesRoot"] = noticesRoot;
        var snapshot = SnapshotPayload(nativeRoot, noticesRoot, rid, dependencies);
        var project = SDKCases.Consumer(context, "actual-native-input", properties, dependencies);
        var result = await ProcessRunner.RunAsync(context, "actual-native-input",
            ["msbuild", project, "-nologo", "-verbosity:quiet", "-target:RPFValidateOptionalNativeAssets", "-getItem:Content"]).ConfigureAwait(false);
        Program.Require(result.ExitCode == 0, "Actual native input validation failed.");
        var items = SDKCases.ParseQuery(result.Stdout)["Items"]!["Content"]!.AsArray();
        VerifyPositiveItems(context, items, nativeRoot, noticesRoot, rid, dependencies);
        foreach (var pair in snapshot)
        {
            Program.Require(Program.Hash(pair.Key) == pair.Value, $"Actual positive input changed during validation: {pair.Key}");
        }
        result.Record["consumer"] = Program.Identity(project);
        result.Record["scope"] = "Actual validation and copy/publish item metadata only; no native load, package publication or output-copy execution.";
        context.Receipt["positiveNativeInputStatus"] = "ValidatedActualItemsAndHashesOnly";
        context.Passed(result);
    }

    private static void VerifyPositiveItems(RunContext context, JsonArray items, string nativeRoot, string noticesRoot, string rid, string[] dependencies)
    {
        var platform = rid.Split('-')[0];
        var prefix = platform == "win" ? string.Empty : "lib";
        var extension = platform switch { "win" => ".dll", "linux" => ".so", "osx" => ".dylib", _ => throw new InvalidOperationException("Unsupported positive RID.") };
        var expected = new[] { "rpf_media", "rpf_viewport_native" }.Select(name => Path.GetFullPath(Path.Combine(nativeRoot, rid, prefix + name + extension))).ToArray();
        var notices = Directory.EnumerateFiles(noticesRoot, "*", SearchOption.AllDirectories).Select(Path.GetFullPath).Order(StringComparer.Ordinal).ToArray();
        Program.Require(notices.Length > 0, "Positive notice input is empty.");
        var actual = items.Select(static item => SDKCases.Text(item!, "FullPath")).Select(Path.GetFullPath).Order(StringComparer.Ordinal);
        Program.Require(actual.SequenceEqual(expected.Concat(dependencies).Concat(notices).Order(StringComparer.Ordinal), StringComparer.Ordinal), "Exact actual native/dependency/notice content items mismatch.");
        var identities = new JsonArray();
        foreach (var item in items)
        {
            var path = Path.GetFullPath(SDKCases.Text(item!, "FullPath"));
            Program.Require(SDKCases.Text(item!, "CopyToOutputDirectory") == "PreserveNewest" && SDKCases.Text(item!, "CopyToPublishDirectory") == "PreserveNewest", "Actual content copy metadata mismatch.");
            Program.Require(expected.Concat(dependencies).Contains(path, StringComparer.Ordinal) ? SDKCases.Text(item!, "Link") == Path.GetFileName(path) : SDKCases.Text(item!, "Link").Replace('\\', '/').StartsWith("licenses/optional-native/", StringComparison.Ordinal), "Actual content destination mismatch.");
            identities.Add((JsonNode)Program.Identity(path));
        }

        context.Receipt["positiveNativePayloadFiles"] = identities;
        context.Receipt["positiveNativePayloadLimits"] = "Hashes identify supplied files, not authenticity, linkage completeness or valid configuration-specific licenses. No native invocation or Windows/macOS/other-RID execution.";
    }

    private static string[] ReadDependencies(RunContext context, string path)
    {
        path = Path.GetFullPath(path);
        var dependencies = JsonNode.Parse(File.ReadAllText(path))!.AsArray().Select(static node => Path.GetFullPath(node!.GetValue<string>())).ToArray();
        Program.Require(dependencies.Distinct(StringComparer.Ordinal).Count() == dependencies.Length, "Dependency list contains duplicates.");
        context.Receipt["explicitDependencyList"] = Program.Identity(path);
        return dependencies;
    }

    private static Dictionary<string, string> SnapshotPayload(string nativeRoot, string noticesRoot, string rid, string[] dependencies)
    {
        var selected = Path.Combine(nativeRoot, rid);
        Program.Require(Directory.Exists(selected), "Selected positive RID input directory does not exist.");
        var files = Directory.EnumerateFiles(selected, "*", SearchOption.AllDirectories).Concat(Directory.EnumerateFiles(noticesRoot, "*", SearchOption.AllDirectories)).Concat(dependencies).Select(Path.GetFullPath).Distinct(StringComparer.Ordinal);
        return files.ToDictionary(static path => path, Program.Hash, StringComparer.Ordinal);
    }
}
