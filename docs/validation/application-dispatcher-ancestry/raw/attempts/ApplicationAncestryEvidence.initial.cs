using System.Diagnostics;
using System.Formats.Tar;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length != 4) throw new ArgumentException("Supply candidate source root, read-only Git root, exact admission parent and new stage directory.");
var root = Path.GetFullPath(args[0]);
var gitRoot = Path.GetFullPath(args[1]);
var parent = args[2];
var stage = Path.GetFullPath(args[3]);
if (Directory.Exists(stage)) throw new InvalidOperationException("A frozen stage is never overwritten.");
var validation = Path.Combine(root, "docs/validation/application-dispatcher-ancestry");
var raw = Path.Combine(validation, "raw");
var checks = new Dictionary<string, bool>(StringComparer.Ordinal);
var jsonOptions = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
void Check(string name, bool value) { checks.Add(name, value); if (!value) throw new InvalidOperationException(name); }
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
JsonElement Read(string path) { using var doc = JsonDocument.Parse(File.ReadAllBytes(path)); return doc.RootElement.Clone(); }
void Write(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, jsonOptions) + "\n", new UTF8Encoding(false));
byte[] Git(params string[] arguments)
{
    var start = new ProcessStartInfo("git") { WorkingDirectory = gitRoot, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start) ?? throw new InvalidOperationException("git did not start");
    var error = process.StandardError.ReadToEndAsync();
    using var output = new MemoryStream();
    process.StandardOutput.BaseStream.CopyTo(output);
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException(error.GetAwaiter().GetResult());
    return output.ToArray();
}

foreach (var step in new[] { "010-wpf-fixture-build", "030-framework-build", "031-facade-compatibility-restore", "040-presentation-build", "041-presentation-run", "042-construction-probe-restore", "042-construction-probe-build", "050-facade-build", "051-compatibility-build", "052-final-probe-build", "060-original-wpf-replay", "060-proposed-wpf-replay", "061-declaration-metadata", "062-owner-test-discovery", "063-preflight-test-discovery" })
    Check(step, File.ReadAllText(Path.Combine(raw, step + ".exit-code.txt")).Trim() == "0");
var presentation = File.ReadAllText(Path.Combine(raw, "041-presentation-run.stdout.log"));
Check("full969NoFailuresOrSkips", presentation.Contains("total: 969", StringComparison.Ordinal) && presentation.Contains("succeeded: 969", StringComparison.Ordinal) && presentation.Contains("failed: 0", StringComparison.Ordinal) && presentation.Contains("skipped: 0", StringComparison.Ordinal));
var cases = Read(Path.Combine(validation, "commands.json")).GetProperty("freshConstructionCases").EnumerateArray().Select(value => value.GetString()!).ToArray();
Check("twelveFreshCases", cases.Length == 12);
foreach (var name in cases)
{
    var prefix = Path.Combine(raw, "construction", name);
    var result = Read(prefix + ".stdout.json");
    Check("construction:" + name, File.ReadAllText(prefix + ".exit-code.txt").Trim() == "0" && result.GetProperty("scenario").GetString() == name && result.GetProperty("requirements").EnumerateObject().All(property => property.Value.ValueKind == JsonValueKind.True));
}
const string fixtureHash = "6ade3bed691c2a073205bca18ab03aa00bca7bb591cc662f0823fa7f99a9983e";
var originalRuntime = "/tmp/rpf-ancestry-ec804-original";
var proposedRuntime = "/tmp/rpf-ancestry-ec804-proposed";
foreach (var side in new[] { "original", "proposed" })
{
    var runtime = side == "original" ? originalRuntime : proposedRuntime;
    var replay = Read(Path.Combine(raw, "060-" + side + "-wpf-replay.stdout.json"));
    Check(side + "FixtureUnmodified", replay.GetProperty("passed").GetBoolean() && replay.GetProperty("fixtureSha256Before").GetString() == fixtureHash && replay.GetProperty("fixtureSha256After").GetString() == fixtureHash && Hash(Path.Combine(runtime, "WpfApplicationOwner.dll")) == fixtureHash);
    Check(side + "LiteralResult", side == "original" ? replay.GetProperty("constraintFailure").GetBoolean() && replay.GetProperty("actualFailureType").GetString() == "System.Security.VerificationException" : replay.GetProperty("actualReturn").GetInt32() == 23 && replay.GetProperty("actualFailure").ValueKind == JsonValueKind.Null);
    foreach (var assembly in replay.GetProperty("loadedAssemblies").EnumerateArray())
    {
        var path = assembly.GetProperty("path").GetString()!;
        var context = assembly.GetProperty("loadContext").GetString();
        Check(side + "LoadedHash:" + context + ":" + path, Hash(path) == assembly.GetProperty("sha256").GetString());
        var name = assembly.GetProperty("name").GetString()!.Split(',')[0];
        if (name.StartsWith("RPF.", StringComparison.Ordinal) || name is "WindowsBase" or "PresentationFramework" or "PresentationCore" or "System.Xaml" or "WpfApplicationOwner" or "ApplicationAncestryProbe")
            Check(side + "IsolatedFirstParty:" + context + ":" + path, path.StartsWith(runtime + Path.DirectorySeparatorChar, StringComparison.Ordinal));
    }
}
var runtimeFiles = Directory.GetFiles(originalRuntime, "*.dll").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
Check("sameRuntimeDllNames", runtimeFiles.SequenceEqual(Directory.GetFiles(proposedRuntime, "*.dll").Select(Path.GetFileName).Order(StringComparer.Ordinal), StringComparer.Ordinal));
var changedRuntime = runtimeFiles.Where(name => Hash(Path.Combine(originalRuntime, name!)) != Hash(Path.Combine(proposedRuntime, name!))).ToArray();
Check("onlyRealFrameworkDllDiffers", changedRuntime.SequenceEqual(new[] { "PresentationFramework.dll" }, StringComparer.Ordinal));
Check("realCandidateFrameworkExecutedByFullTests", Hash(Path.Combine(proposedRuntime, "PresentationFramework.dll")) == Hash(Path.Combine(root, "src/RPF.PresentationFramework/bin/Release/net10.0/PresentationFramework.dll")) && Hash(Path.Combine(proposedRuntime, "PresentationFramework.dll")) == Hash(Path.Combine(root, "tests/RPF.Presentation.Tests/bin/Release/net10.0/PresentationFramework.dll")));
var metadata = Read(Path.Combine(raw, "061-declaration-metadata.stdout.json"));
Check("referenceAndFixtureDeclarationAudit", metadata.GetProperty("passed").GetBoolean() && metadata.GetProperty("fixture").GetProperty("Passed").GetBoolean());
var allocationRows = new List<object>();
for (var pair = 1; pair <= 3; pair++)
    foreach (var side in new[] { "original", "proposed" })
    {
        var prefix = Path.Combine(raw, "allocations", pair + "-" + side);
        var allocation = Read(prefix + ".stdout.json");
        var bytes = allocation.GetProperty("constructorBytes").GetInt64();
        Check("allocation:" + pair + ":" + side, File.ReadAllText(prefix + ".exit-code.txt").Trim() == "0" && bytes == 976 && allocation.GetProperty("exactCurrent").GetBoolean() && allocation.GetProperty("ownerDispatcherPreserved").GetBoolean() && allocation.GetProperty("dispatcherReferenceFields").GetArrayLength() == 1);
        allocationRows.Add(new { pair, side, constructorBytes = bytes, fields = allocation.GetProperty("dispatcherReferenceFields") });
    }
var sourceRows = new List<SourceGuard>();
using (var archive = new MemoryStream(Git("archive", "--format=tar", parent, "src", "build", "schema", "tests/RPF.Presentation.Tests", "tests/RPF.Application.Construction.Probe")))
using (var reader = new TarReader(archive))
{
    TarEntry? entry;
    while ((entry = reader.GetNextEntry()) is not null)
    {
        if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) || entry.DataStream is null) continue;
        var candidate = Path.Combine(root, entry.Name);
        Check("parentSourceExists:" + entry.Name, File.Exists(candidate));
        var original = Convert.ToHexStringLower(SHA256.HashData(entry.DataStream));
        sourceRows.Add(new(entry.Name, original, Hash(candidate)));
    }
}
Check("onlyApplicationSourceDiffersFromAdmissionParent", sourceRows.Where(row => row.OriginalSha256 != row.Sha256).Select(row => row.Path).SequenceEqual(new[] { "src/RPF.PresentationFramework/Application.cs" }, StringComparer.Ordinal));
Check("exactCurrentApplicationPrerequisite", sourceRows.Single(row => row.Path == "src/RPF.PresentationFramework/Application.cs").OriginalSha256 == "9974aef4e033446ebf9e2ce401a590e98c9f7cfa6ec6014585f5db61a1a7a021");
Check("currentFacadeSource", Hash(Path.Combine(root, "src/RPF.WindowsBase.Facade/TypeForwarders.cs")) == "797bf637d7797e39b000d2ebae126630a4ce70f2efff7923c51837993bb77172");
var priorGuide = Git("show", parent + ":docs/application-construction-lifetime.md");
Check("exactCurrentGuidePrerequisite", Digest(priorGuide) == "9ffd2a80185153c0b78f55b55e4150c033ca3a7dcaf5c8136d602c5d6db53418");
Check("unchangedRunRegressionTests", sourceRows.Single(row => row.Path == "tests/RPF.Presentation.Tests/ApplicationRunOwnerPreflightTests.cs") is var runTests && runTests.OriginalSha256 == runTests.Sha256);
Write(Path.Combine(validation, "closure/admission-parent-source.json"), new { parent, scope = "Pinned parent Git objects against actual candidate files; only existing Application source changes. New ownership tests are separate additions.", sources = sourceRows });
Write(Path.Combine(raw, "070-evidence.json"), new
{
    status = "ScopedApplicationDispatcherAncestryPassed", admissionParent = parent,
    executedParent = "ec804723ae1aeefab902ce7e8e47f4de5625560c plus the three Current products and two Current test prerequisites",
    presentation = new { total = 969, passed = 969, failed = 0, skipped = 0 }, freshConstructionProcesses = cases.Length,
    fixtureSha256 = fixtureHash, changedRuntimeDlls = changedRuntime, allocations = allocationRows,
    scope = "Managed .NET 10 owner/ancestry/MainWindow-null compatibility only. No Windows WPF runtime, complete Application, native GUI, signing, SDK packaging, publication or timing claim.",
    checks
});
var paths = new HashSet<string>(StringComparer.Ordinal)
{
    "README.md",
    "src/RPF.PresentationFramework/Application.cs", "tests/RPF.Presentation.Tests/ApplicationDispatcherTests.cs",
    "docs/application-construction-lifetime.md", "docs/application-dispatcher-ownership.md"
};
foreach (var directory in new[] { "docs/validation/application-dispatcher-ancestry", "tools/ApplicationAncestryProbe", "tools/ApplicationAncestryEvidence" })
    foreach (var file in Directory.EnumerateFiles(Path.Combine(root, directory), "*", SearchOption.AllDirectories))
    {
        var path = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
        if (!path.Split('/').Any(part => part is "bin" or "obj")) paths.Add(path);
    }
var allowed = new HashSet<string>(new[] { ".cs", ".csproj", ".props", ".targets", ".slnx", ".md", ".txt", ".json", ".log", ".png", ".xaml", ".rs", ".toml", ".lock", ".patch", ".sha256" }, StringComparer.Ordinal);
var existing = Encoding.UTF8.GetString(Git("ls-tree", "-r", "--name-only", parent)).Split('\n', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
var inputs = new List<AdmissionInput>();
Directory.CreateDirectory(stage);
foreach (var path in paths.Order(StringComparer.Ordinal))
{
    if (!allowed.Contains(Path.GetExtension(path)) || path.Contains("Browser", StringComparison.OrdinalIgnoreCase) || path.Contains("Servo", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Disallowed admission path: " + path);
    var target = Path.Combine(stage, "proposals", path);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.Copy(Path.Combine(root, path), target);
    var original = existing.Contains(path) ? Digest(Git("show", parent + ":" + path)) : null;
    inputs.Add(new(path, target, original, Hash(target)));
}
Write(Path.Combine(stage, "inputs.json"), inputs);
Write(Path.Combine(stage, "manifest.json"), new { expectedParent = parent, sourceRoot = root, scope = "Ancestry delta only; constructor feature is already committed. Earlier evidence remains frozen.", inputs });
Console.WriteLine(JsonSerializer.Serialize(new { status = "ScopedApplicationDispatcherAncestryPassed", stage, inputs = inputs.Count, modified = inputs.Count(input => input.OriginalSha256 is not null), checks = checks.Count, allChecksPassed = checks.Values.All(value => value), manifestSha256 = Hash(Path.Combine(stage, "manifest.json")) }, jsonOptions));

internal sealed record SourceGuard(string Path, string OriginalSha256, string Sha256);
internal sealed record AdmissionInput(string Path, string Source, string? OriginalSha256, string Sha256);
