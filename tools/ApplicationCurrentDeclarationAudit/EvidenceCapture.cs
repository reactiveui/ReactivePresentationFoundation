using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class EvidenceCapture
{
    internal static int Run(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ArgumentException("Supply source clone, original clone, original SDK stage and proposed SDK stage.");
        }

        var root = Path.GetFullPath(args[0]);
        var originalRoot = Path.GetFullPath(args[1]);
        var original = Path.GetFullPath(args[2]);
        var proposed = Path.GetFullPath(args[3]);
        var docs = Path.Combine(root, "docs/validation/application-current-compatibility");
        var raw = Path.Combine(docs, "raw");
        var products = new[] { "src/RPF.PresentationFramework/Application.cs", "src/RPF.PresentationFramework/ApplicationConstruction.cs", "src/RPF.PresentationFramework/PresentationRuntime.cs" };
        var sources = products.Concat(new[] { "tests/RPF.Application.Construction.Probe/Program.cs", "tests/RPF.Presentation.Tests/ApplicationTests.cs", "tools/ApplicationCurrentDeclarationAudit/Program.cs", "tools/ApplicationCurrentDeclarationAudit/EvidenceCapture.cs" }).Select(path => new { relativePath = path, file = Hash(Path.Combine(root, path)) }).ToArray();
        var originalSources = products.Select(path => new { relativePath = path, file = Hash(Path.Combine(originalRoot, path)) }).ToArray();
        var fixture = Directory.GetFiles(Path.Combine(docs, "fixture")).Order(StringComparer.Ordinal).Select(path => new
        {
            expected = Hash(path), original = Hash(Path.Combine(original, "fixture", Path.GetFileName(path))), proposed = Hash(Path.Combine(proposed, "fixture", Path.GetFileName(path))),
        }).ToArray();
        var fixtureMatches = fixture.All(item => item.expected.sha256 == item.original.sha256 && item.expected.sha256 == item.proposed.sha256);
        var packages = Directory.GetFiles(Path.Combine(original, "feed"), "*.nupkg").Order(StringComparer.Ordinal).Select(path => new { original = Hash(path), proposed = Hash(Path.Combine(proposed, "feed", Path.GetFileName(path))) }).ToArray();
        var changed = packages.Where(item => item.original.sha256 != item.proposed.sha256).ToArray();
        var archiveGuard = packages.Length == 17 && changed.Length == 1 && Path.GetFileName(changed[0].original.path) == "RPF.PresentationFramework.0.1.0-preview.0.132.nupkg";
        var generated = new[] { "CurrentConstructor.App.g.cs", "CurrentConstructor.MainWindow.g.cs" }.Select(name => new
        {
            original = Hash(Path.Combine(original, "fixture/obj/rpf-xaml/Release/net10.0", name)),
            proposed = Hash(Path.Combine(proposed, "fixture/obj/rpf-xaml/Release/net10.0", name)),
        }).ToArray();
        var generatedMatches = generated.All(item => item.original.sha256 == item.proposed.sha256);
        var loaded = new[] { original, proposed }.Select(stage => new
        {
            stage,
            application = Hash(Path.Combine(stage, "fixture/bin/Release/net10.0/CurrentConstructor.dll")),
            presentation = Hash(Path.Combine(stage, "fixture/bin/Release/net10.0/PresentationFramework.dll")),
            archivePresentationSha256 = ArchiveHash(Path.Combine(stage, "feed/RPF.PresentationFramework.0.1.0-preview.0.132.nupkg"), "lib/net10.0/PresentationFramework.dll"),
            bootstrap = Hash(Path.Combine(stage, "cache/rpf.sdk/0.1.0-preview.0.132/Sdk/WpfBootstrap.cs")),
        }).ToArray();
        var runtimeMatches = loaded.All(item => item.presentation.sha256 == item.archivePresentationSha256) && loaded[0].bootstrap.sha256 == loaded[1].bootstrap.sha256;
        var probes = Directory.GetFiles(raw, "probe-*.stdout.json").Order(StringComparer.Ordinal).Select(path => new
        {
            file = Hash(path),
            requirementsPassed = JsonNode.Parse(File.ReadAllText(path))!["requirements"]!.AsObject().All(requirement => requirement.Value!.GetValue<bool>()),
            exitCode = int.Parse(File.ReadAllText(Path.ChangeExtension(path, null).Replace(".stdout", ".exit-code", StringComparison.Ordinal) + ".txt"), System.Globalization.CultureInfo.InvariantCulture),
        }).ToArray();
        var exits = Directory.GetFiles(raw, "*.exit-code.txt").Order(StringComparer.Ordinal).Select(path => new { file = Hash(path), exitCode = int.Parse(File.ReadAllText(path), System.Globalization.CultureInfo.InvariantCulture) }).ToArray();
        var requiredSteps = new[] { "001-probe-build", "002-presentation-build", "003-presentation-run", "010-sdk-original-build", "011-sdk-original-run", "012-framework-pack", "013-sdk-proposed-build", "014-sdk-proposed-run", "020-audit-build", "021-audit-run" };
        var expectedExits = requiredSteps.All(step => exits.Any(item => Path.GetFileName(item.file.path) == step + ".exit-code.txt")) && exits.All(item => item.exitCode == (Path.GetFileName(item.file.path).StartsWith("011-sdk-original-run", StringComparison.Ordinal) ? 134 : 0));
        var presentationLog = File.ReadAllText(Path.Combine(raw, "003-presentation-run.stdout.log"));
        var presentationPassed = presentationLog.Contains("Test run summary: Passed!", StringComparison.Ordinal) && presentationLog.Contains("failed: 0", StringComparison.Ordinal) && presentationLog.Contains("skipped: 0", StringComparison.Ordinal);
        var metadata = JsonNode.Parse(File.ReadAllText(Path.Combine(raw, "021-audit-run.stdout.json")))!;
        var metadataPassed = metadata["shapeMatches"]!.GetValue<bool>();
        var sourceGuardsUnchanged = File.ReadAllBytes(Path.Combine(raw, "source-before.sha256")).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(raw, "source-after.sha256")));
        var candidate = JsonNode.Parse(File.ReadAllText(Path.Combine(raw, "014-sdk-proposed-run.stdout.json")))!.AsObject();
        var candidatePassed = candidate.All(item => item.Key is "constructorOwner" or "applicationWindowsAfterShutdown" or "nativeGuiClaim" || item.Value!.GetValue<bool>()) && candidate["applicationWindowsAfterShutdown"]!.GetValue<int>() == 0 && !candidate["nativeGuiClaim"]!.GetValue<bool>();
        var negative = File.ReadAllText(Path.Combine(raw, "011-sdk-original-run.stderr.log")).Contains("No application has been activated.", StringComparison.Ordinal);
        var passed = fixtureMatches && archiveGuard && generatedMatches && runtimeMatches && expectedExits && presentationPassed && metadataPassed && sourceGuardsUnchanged && candidatePassed && negative && probes.Length == 12 && probes.All(item => item.requirementsPassed && item.exitCode == 0);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            status = passed ? "ScopedApplicationCurrentCompatibilityPassed" : "Failed",
            sourceParent = "d2dee01a4a0b3a2f81f9ae2dee4faeb3445910b8",
            scope = "Linux x64 .NET 10; actual derived base publication and null absence; original/proposed real packaged generated SDK entry point with injected managed window host. No WPF runtime, native GUI, performance, signing, publishing or full Application parity claim.",
            executionRuntime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            executionTool = Hash(System.Reflection.Assembly.GetExecutingAssembly().Location),
            fixtureMatches, archiveGuard, generatedMatches, runtimeMatches, candidatePassed, negative, expectedExits, presentationPassed, metadataPassed, sourceGuardsUnchanged,
            sources, originalSources, fixture, packages, generated, loaded, probes, exits,
            publicDocumentation = Directory.GetFiles(Path.Combine(docs, "source/reference")).Order(StringComparer.Ordinal).Select(Hash).ToArray(),
            managedExecutionInputs = new[] { "tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll", "tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.deps.json", "tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.runtimeconfig.json", "tests/RPF.Presentation.Tests/bin/Release/net10.0/PresentationFramework.dll", "tests/RPF.Application.Construction.Probe/bin/Release/net10.0/RPF.Application.Construction.Probe.dll", "tests/RPF.Application.Construction.Probe/bin/Release/net10.0/RPF.Application.Construction.Probe.deps.json", "tests/RPF.Application.Construction.Probe/bin/Release/net10.0/RPF.Application.Construction.Probe.runtimeconfig.json", "tests/RPF.Application.Construction.Probe/bin/Release/net10.0/PresentationFramework.dll" }.Select(path => Hash(Path.Combine(root, path))).ToArray(),
            raw = Directory.GetFiles(raw).Where(path => !Path.GetFileName(path).StartsWith("030-", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(Hash).ToArray(),
        }, new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }

    private static string ArchiveHash(string archive, string entry)
    {
        using var zip = ZipFile.OpenRead(archive);
        using var data = (zip.GetEntry(entry) ?? throw new InvalidDataException("The actual package runtime entry is missing.")).Open();
        return Convert.ToHexStringLower(SHA256.HashData(data));
    }

    private static FileHash Hash(string path) => new(Path.GetFullPath(path), new FileInfo(path).Length, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));

    private sealed record FileHash(string path, long bytes, string sha256);
}
