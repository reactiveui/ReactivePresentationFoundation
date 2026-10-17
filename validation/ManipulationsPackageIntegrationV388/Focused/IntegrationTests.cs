using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

[NotInParallel]
public sealed class IntegrationTests
{
    private const string RibbonPath = "lib/net8.0/System.Windows.Controls.Ribbon.dll";
    private const string ManipulationsPath = "lib/net8.0/System.Windows.Input.Manipulations.dll";
    private static FrozenInputs Inputs => InputsGuard.Read(Environment.GetEnvironmentVariable("RPF_V388_INPUTS") ?? throw new InvalidOperationException("RPF_V388_INPUTS must name Driver-prepared inputs.json."));

    [Test]
    public async Task CompleteActualTwentyOnePackageFeedPassesInspection()
    {
        using var fixture = new Fixture(Inputs);
        var result = await fixture.Cli(0, "--allow-partial-native");
        fixture.Record("inspection-positive", result);
        InputsGuard.Require(result.Code == 0, "Complete actual twenty-one-package CLI inspection failed: " + result.Exception);
    }

    [Test]
    [Arguments("missing-package", "Expected 21 packages; found 20.")]
    [Arguments("duplicate-package", "Expected 21 packages; found 22.")]
    [Arguments("duplicate-package-id", "Unexpected or duplicate package:")]
    [Arguments("unknown-package-id", "Unexpected or duplicate package:")]
    [Arguments("package-version", "differs from")]
    [Arguments("wrong-owner", "Unexpected managed payload System.Windows.Input.Manipulations.")]
    [Arguments("identity-name", "Unexpected manipulations assembly identity:")]
    [Arguments("identity-version", "Unexpected manipulations assembly identity:")]
    [Arguments("identity-culture", "Unexpected manipulations assembly identity:")]
    [Arguments("identity-key", "Unexpected manipulations assembly identity:")]
    [Arguments("identity-flag", "Unexpected manipulations assembly identity:")]
    [Arguments("malformed-pe", "BadImageFormatException")]
    public async Task InspectionRejectsManipulationsSetOwnerAndIdentityErrors(string scenario, string diagnostic)
    {
        using var fixture = new Fixture(Inputs);
        var package = fixture.Package("RPF.Input.Manipulations");
        if (scenario == "missing-package") File.Delete(package);
        else if (scenario == "duplicate-package") File.Copy(package, Path.Combine(fixture.PackageDirectory, "validation-only-duplicate.nupkg"));
        else if (scenario == "duplicate-package-id") File.Copy(fixture.Package("RPF.Core"), fixture.Package("RPF.Reactive"), true);
        else if (scenario == "unknown-package-id") EditMetadata(package, "id", "RPF.ValidationOnlyUnknown");
        else if (scenario == "package-version") EditMetadata(package, "version", "987.654.321-validation-only");
        else if (scenario == "wrong-owner")
        {
            using var source = ZipFile.OpenRead(package);
            Put(fixture.Package("RPF.Core"), ManipulationsPath, Read(source.GetEntry(ManipulationsPath)!));
        }
        else if (scenario == "malformed-pe") Put(package, ManipulationsPath, [0, 1, 2, 3]);
        else
        {
            // Each negative falsifies exactly one && term; all earlier terms remain true.
            // Metadata-only PEs are confined to copied negative fixtures, never the positive feed.
            var name = scenario == "identity-name" ? "ValidationOnly.WrongManipulations" : "System.Windows.Input.Manipulations";
            var version = scenario == "identity-version" ? new Version(9, 0, 0, 0) : new Version(10, 0, 0, 0);
            var culture = scenario == "identity-culture" ? "fr-FR" : "";
            var key = scenario == "identity-key" ? new byte[] { 1, 2, 3, 4 } : Convert.FromHexString("00000000000000000400000000000000");
            Put(package, ManipulationsPath, ValidationOnlyAssembly(name, version, culture, key, scenario != "identity-flag"));
        }
        var result = await fixture.Cli(0, "--allow-partial-native");
        fixture.Record("inspection-manipulations-" + scenario, result);
        InputsGuard.Require(result.Code != 0 && result.Exception.Contains(diagnostic, StringComparison.Ordinal), scenario + " did not fail for the expected CLI reason: " + result.Exception);
    }

    [Test]
    [Arguments("missing-net8", "Manipulations package must contain exactly one canonical DLL")]
    [Arguments("missing-net9", "Manipulations package must contain exactly one canonical DLL")]
    [Arguments("missing-net10", "Manipulations package must contain exactly one canonical DLL")]
    [Arguments("missing-net11", "Manipulations package must contain exactly one canonical DLL")]
    [Arguments("duplicate-net8", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("duplicate-net9", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("duplicate-net10", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("duplicate-net11", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-lib", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-tools", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-ref", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-runtimes", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-tools-case", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-ref-case", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("extra-runtimes-case", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("case-lib", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("case-filename", "Unexpected or duplicate manipulations DLL entry:")]
    [Arguments("case-extension", "Unexpected or duplicate manipulations DLL entry:")]
    public async Task InspectionRequiresExactlyFourCanonicalManipulationsDllPaths(string scenario, string diagnostic)
    {
        using var fixture = new Fixture(Inputs);
        var package = fixture.Package("RPF.Input.Manipulations");
        using (var zip = ZipFile.Open(package, ZipArchiveMode.Update))
        {
            var source = zip.GetEntry(ManipulationsPath)!;
            var bytes = Read(source);
            if (scenario.StartsWith("missing-", StringComparison.Ordinal))
                zip.GetEntry($"lib/{scenario[8..]}.0/System.Windows.Input.Manipulations.dll")!.Delete();
            else if (scenario.StartsWith("duplicate-", StringComparison.Ordinal))
                Write(zip.CreateEntry($"lib/{scenario[10..]}.0/System.Windows.Input.Manipulations.dll"), bytes);
            else
            {
                var path = scenario switch
                {
                    "extra-lib" => "lib/net8.0/ValidationOnlyExtra.dll",
                    "extra-tools" => "tools/net8.0/System.Windows.Input.Manipulations.dll",
                    "extra-ref" => "ref/net8.0/System.Windows.Input.Manipulations.dll",
                    "extra-runtimes" => "runtimes/linux-x64/native/System.Windows.Input.Manipulations.dll",
                    "extra-tools-case" => "Tools/net8.0/System.Windows.Input.Manipulations.DLL",
                    "extra-ref-case" => "Ref/net8.0/System.Windows.Input.Manipulations.DLL",
                    "extra-runtimes-case" => "Runtimes/linux-x64/native/System.Windows.Input.Manipulations.DLL",
                    "case-lib" => "Lib/net8.0/System.Windows.Input.Manipulations.dll",
                    "case-filename" => "lib/net8.0/system.windows.input.manipulations.dll",
                    "case-extension" => "lib/net8.0/System.Windows.Input.Manipulations.DLL",
                    _ => throw new InvalidOperationException("Unknown negative path scenario.")
                };
                if (scenario.StartsWith("case-", StringComparison.Ordinal)) source.Delete();
                Write(zip.CreateEntry(path), bytes);
            }
        }
        var result = await fixture.Cli(0, "--allow-partial-native");
        fixture.Record("inspection-manipulations-path-" + scenario, result);
        InputsGuard.Require(result.Code != 0 && result.Exception.Contains(diagnostic, StringComparison.Ordinal), scenario + " did not fail for the expected exact DLL-set reason: " + result.Exception);
    }

    [Test]
    [Arguments("missing-package", "Expected 21 packages; found 20.")]
    [Arguments("package-id", "Unexpected or duplicate package:")]
    [Arguments("package-version", "differs from")]
    [Arguments("assembly-name", "Unexpected Ribbon assembly identity or payload path:")]
    [Arguments("assembly-version", "Unexpected Ribbon assembly identity or payload path:")]
    [Arguments("assembly-culture", "Unexpected Ribbon assembly identity or payload path:")]
    [Arguments("assembly-key", "Unexpected Ribbon assembly identity or payload path:")]
    [Arguments("assembly-path", "Unexpected Ribbon assembly identity or payload path:")]
    [Arguments("wrong-owner", "Unexpected managed payload System.Windows.Controls.Ribbon.")]
    [Arguments("missing-tfm", "RPF.Ribbon framework assets differ:")]
    public async Task InspectionRejectsCopiedMalformedFixtures(string scenario, string diagnostic)
    {
        using var fixture = new Fixture(Inputs);
        var ribbon = fixture.Package("RPF.Ribbon");
        if (scenario == "missing-package") File.Delete(ribbon);
        else if (scenario == "package-id") EditMetadata(ribbon, "id", "RPF.Ribbon.ValidationOnlyWrongOwner");
        else if (scenario == "package-version") EditMetadata(ribbon, "version", "987.654.321-validation-only");
        else if (scenario == "wrong-owner")
        {
            using var source = ZipFile.OpenRead(ribbon);
            var original = Read(source.GetEntry(RibbonPath)!);
            Put(fixture.Package("RPF.Core"), "lib/net8.0/System.Windows.Controls.Ribbon.dll", original);
        }
        else if (scenario is "assembly-path" or "missing-tfm")
        {
            using var zip = ZipFile.Open(ribbon, ZipArchiveMode.Update);
            var entry = zip.GetEntry(RibbonPath)!;
            var bytes = Read(entry); entry.Delete();
            if (scenario == "assembly-path") Write(zip.CreateEntry("lib/net8.0/ValidationOnlyWrongFile.dll"), bytes);
        }
        else
        {
            // These minimal metadata-only PEs exist solely to corrupt copied negative fixtures.
            // No validation PE is accepted as a product or used in the positive feed.
            var name = scenario == "assembly-name" ? "ValidationOnly.WrongRibbon" : "System.Windows.Controls.Ribbon";
            var version = scenario == "assembly-version" ? new Version(9, 0, 0, 0) : new Version(10, 0, 0, 0);
            var culture = scenario == "assembly-culture" ? "fr-FR" : "";
            var key = scenario == "assembly-key" ? Array.Empty<byte>() : Convert.FromHexString("00000000000000000400000000000000");
            Put(ribbon, RibbonPath, ValidationOnlyAssembly(name, version, culture, key));
        }
        var result = await fixture.Cli(0, "--allow-partial-native");
        fixture.Record("inspection-" + scenario, result);
        InputsGuard.Require(result.Code != 0 && result.Exception.Contains(diagnostic, StringComparison.Ordinal), scenario + " did not fail for the expected CLI reason: " + result.Exception);
    }

    [Test]
    [Arguments("extensions-hash")]
    [Arguments("extensions-path")]
    public async Task InspectionRejectsUnapprovedGenuineExtensions(string scenario)
    {
        using var fixture = new Fixture(Inputs);
        var package = fixture.Package("RPF.System.Xaml");
        const string canonicalPath = "lib/net8.0/System.Windows.Extensions.dll";
        byte[] original;
        using (var zip = ZipFile.OpenRead(package)) original = Read(zip.GetEntry(canonicalPath)!);
        var path = scenario == "extensions-path" ? "lib/net8.0/ValidationOnlyWrongExtensionsFile.dll" : canonicalPath;
        // Preserve the genuine assembly metadata. A trailing PE overlay byte changes only
        // its reviewed payload hash; the path case retains every original canonical asset.
        var payload = scenario == "extensions-hash" ? original.Concat(new byte[] { 0 }).ToArray() : original;
        var originalHash = Hash(original);
        var payloadHash = Hash(payload);
        InputsGuard.Require((originalHash == payloadHash) == (scenario == "extensions-path"), "Extensions negative mutation has the wrong hash relationship.");
        Put(package, path, payload);
        var result = await fixture.Cli(0, "--allow-partial-native");
        fixture.Record("inspection-" + scenario, result, new { packageId = "RPF.System.Xaml", canonicalPath, path, originalHash, payloadHash });
        InputsGuard.Require(result.Code != 0 && result.Exception.Contains($"Unapproved genuine Extensions payload {path}: {payloadHash}.", StringComparison.Ordinal), scenario + " did not reach the genuine Extensions CLI rejection: " + result.Exception);
    }

    [Test]
    [Arguments("missing-package")]
    [Arguments("duplicate-package")]
    [Arguments("duplicate-id")]
    [Arguments("unknown-id")]
    [Arguments("wrong-version")]
    public async Task ReleaseRejectsTwentyOneSetErrorsBeforeVerifier(string scenario)
    {
        using var fixture = new Fixture(Inputs);
        var package = fixture.Package("RPF.Input.Manipulations");
        if (scenario == "missing-package") File.Delete(package);
        else if (scenario == "duplicate-package") File.Copy(package, Path.Combine(fixture.PackageDirectory, "validation-only-duplicate.nupkg"));
        else if (scenario == "duplicate-id") EditMetadata(package, "id", "RPF.Core");
        else if (scenario == "unknown-id") EditMetadata(package, "id", "RPF.ValidationOnlyUnknown");
        else EditMetadata(package, "version", "987.654.321-validation-only");
        fixture.RecordVerifiers();
        var result = await fixture.Cli(1, "verify", fixture.PackageDirectory, fixture.Input.Version);
        fixture.Record("release-" + scenario, result);
        InputsGuard.Require(result.Code == 1 && result.Exception.Length == 0, "Release set rejection did not return the expected CLI failure code: " + result.Exception);
        InputsGuard.Require(!File.Exists(fixture.Log), "Malformed release reached a verifier process.");
    }

    [Test]
    public async Task ReleasePlansVersionInFreshLocalGitRepository()
    {
        using var fixture = new Fixture(Inputs);
        await Git("init", "--quiet");
        await Git("-c", "user.name=V388 validation", "-c", "user.email=v388@example.invalid", "-c", "commit.gpgsign=false", "commit", "--quiet", "--allow-empty", "-m", "validation-only local release planning fixture");
        foreach (var tag in new[] { "v2.3.4", "v2.3.5-rc.2", "v2.3.5-rc.9", "v2.3.5-beta.99" }) await Git("-c", "tag.gpgSign=false", "tag", tag);
        var result = await fixture.Cli(1, "version", "patch", "rc");
        fixture.Record("release-version-plan", result);
        InputsGuard.Require(result.Code == 0, "Real release version planning failed: " + result.Exception);
        var output = File.ReadAllText(Path.Combine(fixture.Directory, "github-output.txt"));
        InputsGuard.Require(output.Contains("version=2.3.5-rc.10\n", StringComparison.Ordinal) && output.Contains("prerelease=true\n", StringComparison.Ordinal) && output.Contains("sha=" + (await Git("rev-parse", "HEAD")).Trim() + "\n", StringComparison.Ordinal), "Release output contract differs.");

        async Task<string> Git(params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("git") { WorkingDirectory = fixture.Directory, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            using var process = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("Local git fixture could not start.");
            var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            InputsGuard.Require(process.ExitCode == 0, "Local git fixture failed: " + await stderr);
            return await stdout;
        }
    }

    [Test]
    public async Task ReleaseVerifySelectsAllOwnedPayloadsIncludingFourActualManipulationsDlls()
    {
        using var fixture = new Fixture(Inputs);
        var ribbon = fixture.Package("RPF.Ribbon");
        // Independent path contract exercises every alternative on the changed selector line.
        // Protocol recorders prove selection, not Authenticode trust or NuGet signatures.
        string[] selected = ["tools/probes/RPF.ValidationOnly.dll", "lib/probes/WindowsBase.dll", "lib/probes/PresentationCore.dll", "lib/probes/PresentationFramework.dll", "lib/probes/System.Xaml.dll", "tools/probes/System.Windows.Controls.Ribbon.dll", "lib/probes/System.Windows.Input.Manipulations.dll", "tools/probes/System.Windows.Input.Manipulations.dll", "runtimes/win-x64/native/rpf_native.dll", "runtimes/win-arm64/native/rpf_window.dll", "runtimes/win-x64/native/rpf_servo.dll"];
        string[] excluded = ["lib/probes/System.Windows.Extensions.dll", "tools/probes/System.Windows.Extensions.dll", "lib/probes/ThirdParty.dll", "content/System.Windows.Controls.Ribbon.dll", "content/System.Windows.Input.Manipulations.dll", "ref/probes/System.Windows.Input.Manipulations.dll", "lib/probes/system.windows.input.manipulations.dll", "content/RPF.ValidationOnly.dll", "runtimes/win-x64/native/ThirdParty.dll", "runtimes/linux-x64/native/rpf_native.dll", "lib/probes/readme.txt"];
        var expectedSelected = selected.ToDictionary(path => path, path => Probe(path));
        var expectedExcluded = excluded.ToDictionary(path => path, path => Probe(path));
        foreach (var probe in expectedSelected.Concat(expectedExcluded)) Put(ribbon, probe.Key, probe.Value);
        var actualRibbon = new List<string>();
        var actualManipulations = new List<string>();
        var officialExtensions = new List<string>();
        var expectedAllOwned = new List<string>();
        foreach (var package in fixture.Packages)
        {
            using var zip = ZipFile.OpenRead(package);
            foreach (var entry in zip.Entries)
            {
                if (InputsGuard.Frameworks.Any(tfm => entry.FullName == $"lib/{tfm}/System.Windows.Controls.Ribbon.dll")) actualRibbon.Add(Hash(Read(entry)));
                if (InputsGuard.Frameworks.Any(tfm => entry.FullName == $"lib/{tfm}/System.Windows.Input.Manipulations.dll")) actualManipulations.Add(Hash(Read(entry)));
                if (InputsGuard.Frameworks.Any(tfm => entry.FullName == $"lib/{tfm}/System.Windows.Extensions.dll")) officialExtensions.Add(Hash(Read(entry)));
                if (IndependentOwnedContract(entry.FullName)) expectedAllOwned.Add(Hash(Read(entry)));
            }
        }
        InputsGuard.Require(actualRibbon.Count == 4 && actualManipulations.Count == 4 && officialExtensions.Count == 4, "Four actual Ribbon, four actual Manipulations and four official Extensions framework assets required.");
        fixture.RecordVerifiers();
        var before = fixture.Packages.ToDictionary(path => path, InputsGuard.Hash);
        var result = await fixture.Cli(1, "verify", fixture.PackageDirectory, fixture.Input.Version);
        fixture.Record("release-owned-payloads", result, new { actualRibbon, actualManipulations, officialExtensions, expectedAllOwned, expectedSelected = expectedSelected.ToDictionary(row => row.Key, row => Hash(row.Value)), expectedExcluded = expectedExcluded.ToDictionary(row => row.Key, row => Hash(row.Value)) });
        InputsGuard.Require(result.Code == 0, "Release verify protocol failed: " + result.Exception);
        var records = File.ReadAllLines(fixture.Log);
        InputsGuard.Require(records.All(line => line.StartsWith("package:", StringComparison.Ordinal) || line.StartsWith("payload:", StringComparison.Ordinal)), "Unexpected verifier protocol record.");
        var packageCalls = records.Where(line => line.StartsWith("package:", StringComparison.Ordinal)).Select(line => line[8..]).ToArray();
        InputsGuard.Require(packageCalls.Length == 21 && packageCalls.ToHashSet(StringComparer.Ordinal).SetEquals(fixture.Packages), "Release did not verify each of the twenty-one copied packages exactly once.");
        var payloadCalls = records.Where(line => line.StartsWith("payload:", StringComparison.Ordinal)).Select(line => line[8..]).ToArray();
        InputsGuard.Require(payloadCalls.All(hash => hash.Length == 64 && hash.All(Uri.IsHexDigit)), "Malformed verifier payload digest.");
        var payloads = payloadCalls.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var group in actualRibbon.Concat(actualManipulations).Concat(expectedSelected.Values.Select(Hash)).GroupBy(hash => hash, StringComparer.OrdinalIgnoreCase))
            InputsGuard.Require(payloadCalls.Count(hash => hash.Equals(group.Key, StringComparison.OrdinalIgnoreCase)) >= group.Count(), "Owned Ribbon/canonical payload invocation missing: " + group.Key);
        InputsGuard.Require(payloadCalls.Order(StringComparer.OrdinalIgnoreCase).SequenceEqual(expectedAllOwned.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase), "Release selected payload digest multiset/count differs from the complete independent owned-payload contract.");
        foreach (var hash in officialExtensions.Concat(expectedExcluded.Values.Select(Hash))) InputsGuard.Require(!payloads.Contains(hash), "Unowned/official Extensions payload was selected: " + hash);
        foreach (var row in before) InputsGuard.Require(InputsGuard.Hash(row.Key) == row.Value, "Verify changed its copied package: " + row.Key);
    }

    // Independent public path contract applied to every actual copied package entry.
    // Exact digest multiplicities preserve previous owned payloads as well as the new four TFMs.
    private static bool IndependentOwnedContract(string path)
    {
        var parts = path.Split('/');
        if (!path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) return false;
        var name = parts[^1];
        if (parts.Length >= 2 && parts[0] == "runtimes" && parts[1].StartsWith("win-", StringComparison.Ordinal))
            return new[] { "rpf_native.dll", "rpf_window.dll", "rpf_servo.dll" }.Contains(name, StringComparer.Ordinal);
        if (parts[0] is not ("lib" or "tools")) return false;
        return name.StartsWith("RPF.", StringComparison.Ordinal) || new[] { "WindowsBase.dll", "PresentationCore.dll", "PresentationFramework.dll", "System.Xaml.dll", "System.Windows.Controls.Ribbon.dll", "System.Windows.Input.Manipulations.dll" }.Contains(name, StringComparer.Ordinal);
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static byte[] Probe(string path) => Encoding.UTF8.GetBytes("V388 validation-only verifier protocol payload: " + path);
    private static byte[] Read(ZipArchiveEntry entry) { using var stream = entry.Open(); using var copy = new MemoryStream(); stream.CopyTo(copy); return copy.ToArray(); }
    private static void Write(ZipArchiveEntry entry, byte[] bytes) { using var stream = entry.Open(); stream.Write(bytes); }
    private static void Put(string file, string path, byte[] bytes) { using var zip = ZipFile.Open(file, ZipArchiveMode.Update); zip.GetEntry(path)?.Delete(); Write(zip.CreateEntry(path), bytes); }
    private static void EditMetadata(string file, string field, string value)
    {
        using var zip = ZipFile.Open(file, ZipArchiveMode.Update);
        var entry = zip.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        var name = entry.FullName;
        XDocument xml;
        using (var stream = entry.Open()) xml = XDocument.Load(stream);
        xml.Descendants().Single(element => element.Name.LocalName == field).Value = value;
        entry.Delete();
        using var output = zip.CreateEntry(name).Open(); xml.Save(output);
    }
    private static byte[] ValidationOnlyAssembly(string name, Version version, string culture, byte[] key, bool publicKeyFlag = true)
    {
        var metadata = new MetadataBuilder();
        metadata.AddModule(0, metadata.GetOrAddString("validation-only.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssembly(metadata.GetOrAddString(name), version, metadata.GetOrAddString(culture), metadata.GetOrAddBlob(key), publicKeyFlag && key.Length != 0 ? AssemblyFlags.PublicKey : 0, AssemblyHashAlgorithm.Sha256);
        metadata.AddTypeDefinition(TypeAttributes.NotPublic, default, metadata.GetOrAddString("<Module>"), default, default, default);
        var builder = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.ExecutableImage | Characteristics.Dll), new MetadataRootBuilder(metadata), new BlobBuilder(), flags: CorFlags.ILOnly);
        var image = new BlobBuilder(); builder.Serialize(image); return image.ToArray();
    }

    private sealed class Fixture : IDisposable
    {
        public FrozenInputs Input { get; }
        public string Directory { get; }
        public string PackageDirectory => Path.Combine(Directory, "artifacts/packages");
        public string[] Packages => System.IO.Directory.GetFiles(PackageDirectory, "*.nupkg");
        public string Log => Path.Combine(Directory, "verifier-protocol.log");
        private string? verifierPath;
        public Fixture(FrozenInputs inputs)
        {
            Input = inputs; InputsGuard.DuringCollection(inputs);
            Directory = System.IO.Directory.CreateTempSubdirectory("rpf-v388-fixture-").FullName;
            foreach (var source in System.IO.Directory.GetFiles(inputs.Fixture, "*", SearchOption.AllDirectories))
            {
                var destination = Path.Combine(Directory, Path.GetRelativePath(inputs.Fixture, source));
                System.IO.Directory.CreateDirectory(Path.GetDirectoryName(destination)!); File.Copy(source, destination);
            }
        }
        public string Package(string id) => Packages.Single(path =>
        {
            using var zip = ZipFile.OpenRead(path);
            var specification = zip.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
            using var stream = specification.Open();
            return XDocument.Load(stream).Descendants().Single(element => element.Name.LocalName == "id").Value == id;
        });
        public void RecordVerifiers()
        {
            InputsGuard.Require(OperatingSystem.IsLinux(), "Verifier protocol probes require Linux.");
            // Unix Process.Start checks the current executable's directory before PATH.
            // A dotnet-hosted collector would therefore bypass our dotnet recorder.
            var processPath = Environment.ProcessPath ?? throw new InvalidOperationException("Missing collector process path.");
            InputsGuard.Require(Path.GetFileName(processPath) == "Focused" && !File.Exists(Path.Combine(Path.GetDirectoryName(processPath)!, "dotnet")), "Launch the Focused apphost directly for verifier protocol probes; dotnet-hosted collection can bypass PATH recorders.");
            verifierPath = Path.Combine(Directory, "protocol-recorders"); System.IO.Directory.CreateDirectory(verifierPath);
            Script("dotnet", """
                #!/bin/sh
                set -eu
                parent_exe=$(/usr/bin/readlink -f "/proc/$PPID/exe")
                [ "$parent_exe" = "$RPF_V388_FIXED_PROCESS_PATH" ] || exit 78
                [ "$#" -eq 6 ] && [ "$1" = nuget ] && [ "$2" = verify ] && [ "$4" = --all ] && [ "$5" = --certificate-fingerprint ] && [ "$6" = "$RPF_V388_PROTOCOL_FINGERPRINT" ] && [ -f "$3" ] || exit 77
                printf 'package pid=%s ppid=%s parent_exe=%s\n' "$$" "$PPID" "$parent_exe" >> "$RPF_V388_PROTOCOL_LOG.lineage"
                printf 'package:%s\n' "$3" >> "$RPF_V388_PROTOCOL_LOG"
                """);
            Script("osslsigncode", """
                #!/bin/sh
                set -eu
                parent_exe=$(/usr/bin/readlink -f "/proc/$PPID/exe")
                [ "$parent_exe" = "$RPF_V388_FIXED_PROCESS_PATH" ] || exit 78
                [ "$#" -eq 5 ] && [ "$1" = verify ] && [ "$2" = -in ] && [ "$4" = -require-leaf-hash ] && [ "$5" = "sha256:$RPF_V388_PROTOCOL_FINGERPRINT" ] && [ -f "$3" ] || exit 77
                printf 'payload pid=%s ppid=%s parent_exe=%s\n' "$$" "$PPID" "$parent_exe" >> "$RPF_V388_PROTOCOL_LOG.lineage"
                printf 'payload:' >> "$RPF_V388_PROTOCOL_LOG"
                /usr/bin/sha256sum "$3" | /usr/bin/cut -d ' ' -f 1 >> "$RPF_V388_PROTOCOL_LOG"
                """);
        }
        private void Script(string name, string contents)
        {
            if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("Linux verifier recorders required.");
            var path = Path.Combine(verifierPath!, name); File.WriteAllText(path, contents + "\n");
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        public void Record(string name, (int Code, string Exception) result, object? detail = null)
        {
            var observations = Path.Combine(Path.GetDirectoryName(Input.Fixture)!, "observations");
            System.IO.Directory.CreateDirectory(observations);
            InputsGuard.Save(Path.Combine(observations, name + ".json"), new { code = result.Code, exception = result.Exception, consoleEvidence = "CLI stdout/stderr remain with the normal TUnit logging; console text is not captured or asserted here.", fixedProcessPath = Environment.ProcessPath, kernelExecutable = OperatingSystem.IsLinux() ? File.ResolveLinkTarget("/proc/self/exe", true)?.FullName : null, protocol = File.Exists(Log) ? File.ReadAllLines(Log) : [], verifierKernelParentLineage = File.Exists(Log + ".lineage") ? File.ReadAllLines(Log + ".lineage") : [], detail });
        }
        public async Task<(int Code, string Exception)> Cli(int index, params string[] args)
        {
            InputsGuard.DuringCollection(Input);
            var actor = Input.Actors[index];
            // EntryPoint is the compiled public CLI contract, even when its generated method is internal.
            // No private implementation helpers are discovered or invoked.
            var assembly = System.Reflection.Assembly.LoadFrom(actor.Path);
            InputsGuard.Require(Path.GetFullPath(assembly.Location) == actor.Path, "Loaded CLI assembly path differs from the frozen actual actor.");
            InputsGuard.Require(assembly.ManifestModule.ModuleVersionId.ToString() == actor.Mvid, "Loaded CLI actor MVID differs.");
            var entry = assembly.EntryPoint ?? throw new InvalidDataException("Actual CLI has no entry point.");
            var cwd = Environment.CurrentDirectory;
            var names = new[] { "PATH", "RPF_V388_PROTOCOL_LOG", "RPF_V388_PROTOCOL_FINGERPRINT", "RPF_V388_FIXED_PROCESS_PATH", "CERTUM_EMAIL", "CERTUM_OTP", "CERTUM_CERT_FINGERPRINT", "SSIGN_MODULE", "JSIGN_JAR", "NUGET_API_KEY", "GH_TOKEN", "GITHUB_OUTPUT" };
            var environment = names.ToDictionary(name => name, Environment.GetEnvironmentVariable);
            try
            {
                Environment.CurrentDirectory = Directory;
                foreach (var name in names.Where(name => name != "PATH")) Environment.SetEnvironmentVariable(name, null);
                Environment.SetEnvironmentVariable("GITHUB_OUTPUT", Path.Combine(Directory, "github-output.txt"));
                if (verifierPath is not null)
                {
                    Environment.SetEnvironmentVariable("PATH", verifierPath + Path.PathSeparator + environment["PATH"]);
                    Environment.SetEnvironmentVariable("RPF_V388_PROTOCOL_LOG", Log);
                    Environment.SetEnvironmentVariable("RPF_V388_PROTOCOL_FINGERPRINT", new string('A', 64));
                    Environment.SetEnvironmentVariable("RPF_V388_FIXED_PROCESS_PATH", Path.GetFullPath(Environment.ProcessPath!));
                    Environment.SetEnvironmentVariable("CERTUM_CERT_FINGERPRINT", new string('A', 64));
                }
                try
                {
                    var result = entry.Invoke(null, [args]);
                    int code;
                    if (result is Task<int> task) code = await task;
                    else if (result is int value) code = value;
                    else throw new InvalidDataException("Expected actual Task<int>/int CLI entry contract.");
                    return (code, string.Empty);
                }
                catch (Exception error)
                {
                    var actual = error is TargetInvocationException { InnerException: not null } wrapper ? wrapper.InnerException : error;
                    return (1, actual!.ToString());
                }
            }
            finally
            {
                Environment.CurrentDirectory = cwd;
                foreach (var row in environment) Environment.SetEnvironmentVariable(row.Key, row.Value);
                InputsGuard.DuringCollection(Input);
            }
        }
        public void Dispose()
        {
            InputsGuard.Require(Path.GetFileName(Directory).StartsWith("rpf-v388-fixture-", StringComparison.Ordinal) && Path.GetDirectoryName(Directory) == Path.TrimEndingDirectorySeparator(Path.GetTempPath()), "Fixture cleanup escaped fresh temp root.");
            foreach (var file in System.IO.Directory.GetFiles(Directory, "*", SearchOption.AllDirectories)) File.SetAttributes(file, File.GetAttributes(file) & ~FileAttributes.ReadOnly);
            System.IO.Directory.Delete(Directory, recursive: true); InputsGuard.DuringCollection(Input);
        }
    }
}
