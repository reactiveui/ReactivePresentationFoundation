using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Collections.Immutable;
using System.Reflection.PortableExecutable;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using RPF.BuildTools;
using RPF.Wpf.Compatibility;

/// <summary>Admission through root-built product actors and ten actual canonical owner packages.</summary>
[NotInParallel]
public sealed class AdmissionCases
{
    private static readonly string[] Owners =
    [
        "UIAutomationClient", "UIAutomationProvider", "ReachFramework", "System.Printing",
        "PresentationFramework.Aero", "PresentationFramework.Aero2", "PresentationFramework.AeroLite",
        "PresentationFramework.Classic", "PresentationFramework.Luna", "PresentationFramework.Royale",
    ];
    private static Inputs Input => JsonSerializer.Deserialize<Inputs>(File.ReadAllText(Environment.GetEnvironmentVariable("NEXT_ENUM_INPUTS") ?? throw new InvalidOperationException("Root-prepared real inputs required.")))!;
    private static string Identity(string owner) => owner + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";

    /// <summary>Inspects actual archive identity, framework closure, licensing and release payload selection.</summary>
    [Test]
    [Arguments("UIAutomationClient")]
    [Arguments("UIAutomationProvider")]
    [Arguments("ReachFramework")]
    [Arguments("System.Printing")]
    [Arguments("PresentationFramework.Aero")]
    [Arguments("PresentationFramework.Aero2")]
    [Arguments("PresentationFramework.AeroLite")]
    [Arguments("PresentationFramework.Classic")]
    [Arguments("PresentationFramework.Luna")]
    [Arguments("PresentationFramework.Royale")]
    public void ActualOwnerPackageIsAdmitted(string owner)
    {
        var input = Input;
        var payload = input.Owners[owner];
        var inspect = LoadActor(input.InspectActor);
        var release = LoadActor(input.ReleaseActor);
        string id = "RPF." + owner;
        Require(PackageProjectMap.PackageIds.Count == 33 && PackageProjectMap.PackageIds.Distinct(StringComparer.Ordinal).Count() == 33, "Packaging map requires 33 distinct packages.");
        foreach (string name in Owners)
            Require(PackageProjectMap.PackageIds.Count(value => value == "RPF." + name) == 1 && PackageProjectMap.GetProjectPath("RPF." + name) == "src/RPF." + name + "/RPF." + name + ".csproj", "Actual source registration differs: " + name);
        var ids = (HashSet<string>)inspect.GetType("RPF.Tools.InspectPackages+PackageInspectionRunner", true)!.GetField("ExpectedIds", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        Require(ids.Count == 33 && Owners.All(name => ids.Contains("RPF." + name)), "Inspection catalog omitted added packages.");
        var remaining = new HashSet<string>(ids, StringComparer.Ordinal);
        object?[] arguments = [remaining, id, "0.1.1", null];
        Invoke(inspect, "RPF.Tools.InspectPackages+PackageCatalog", "ValidateIdentity", arguments);
        Require(!remaining.Contains(id) && (string)arguments[3]! == "0.1.1", "Inspection identity was not consumed.");
        using var archive = ZipFile.OpenRead(payload.Package);
        var metadata = (System.Xml.Linq.XElement)Invoke(inspect, "RPF.Tools.InspectPackages+PackageMetadataReader", "Read", [archive])!;
        Require(metadata.Element(metadata.Name.Namespace + "id")?.Value == id, "Archive has wrong real package identity.");
        string[] paths = ["lib/net8.0/" + owner + ".dll", "lib/net9.0/" + owner + ".dll", "lib/net10.0/" + owner + ".dll", "lib/net11.0/" + owner + ".dll"];
        Require(archive.Entries.Where(entry => entry.FullName.EndsWith(".dll", StringComparison.Ordinal)).Select(entry => entry.FullName).Order(StringComparer.Ordinal).SequenceEqual(paths.Order(StringComparer.Ordinal)), "Expected precisely four canonical DLLs.");
        foreach (string path in paths)
        {
            var entry = archive.GetEntry(path)!;
            Require(archive.GetEntry(Path.ChangeExtension(path, ".xml")) is not null, "Missing documentation.");
            Invoke(inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "Validate", [entry, id]);
            using var bytes = new MemoryStream();
            using (var stream = entry.Open()) stream.CopyTo(bytes);
            using var pe = new PEReader(new MemoryStream(bytes.ToArray()));
            var reader = pe.GetMetadataReader();
            var assembly = reader.GetAssemblyDefinition();
            Require(reader.GetString(assembly.Name) == owner && assembly.Version == new Version(10, 0, 0, 0) && reader.GetString(assembly.Culture).Length == 0, "Canonical metadata identity differs.");
            Require(reader.GetBlobBytes(assembly.PublicKey).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(input.Repository, "build/keys/microsoft-wpf-public.snk"))) && assembly.Flags == AssemblyFlags.PublicKey, "Canonical public key or flags differ.");
            if (path == "lib/net10.0/" + owner + ".dll")
                Require(System.Security.Cryptography.SHA256.HashData(bytes.ToArray()).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(payload.Owner))), "Loader payload must equal actual package bytes.");
        }
        // Valid owner bytes must not acquire enum-owner admission under unrelated package IDs.
        foreach (string unrelated in new[] { "RPF.Core", "RPF.UIAutomationClienX", "RPF.UIAutomationProvideX", "RPF.ReachFrameworX", "RPF.System.PrintinX" })
        {
            Exception? rejected = null;
            try { Invoke(inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "Validate", [archive.GetEntry("lib/net10.0/" + owner + ".dll")!, unrelated]); }
            catch (InvalidDataException error) { rejected = error; }
            Require(rejected?.Message == "Unexpected managed payload " + owner + ".", "Unrelated package acquired enum-owner admission: " + unrelated);
        }
        Invoke(inspect, "RPF.Tools.InspectPackages+ManagedFrameworkInspector", "Validate", [archive, id]);
        Invoke(inspect, "RPF.Tools.InspectPackages+PackagePayloadInspector", "Validate", [archive, id, "0.1.1", false, new List<string>()]);
        Require(archive.Entries.All(entry => !entry.FullName.StartsWith("runtimes/", StringComparison.Ordinal)), "Enum leaf package must have no native/runtime payload.");
        Require(archive.GetEntry("licenses/DOTNET-WPF-LICENSE.txt") is not null && archive.GetEntry("licenses/NOTICE.txt") is not null, "Pinned-source licensing missing.");
        string prior = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = input.Repository;
            Invoke(inspect, "RPF.Tools.InspectPackages+PackageLicensingInspector", "Validate", [archive, metadata]);
            Invoke(inspect, "RPF.Tools.InspectPackages+PackageReadmeInspector", "Validate", [archive, metadata, id]);
        }
        finally { Environment.CurrentDirectory = prior; }
        var selected = (IEnumerable<ZipArchiveEntry>)Invoke(release, "RPF.Tools.Release", "Payloads", [archive])!;
        Require(selected.Select(entry => entry.FullName).Order(StringComparer.Ordinal).SequenceEqual(paths.Order(StringComparer.Ordinal)), "Actual release omitted canonical owner payloads.");
        Record("package-" + owner, new { owner, package = payload.Package, paths });
    }

    /// <summary>Rejects archive-level mutations of each actual package through the real payload entry point.</summary>
    [Test]
    [Arguments("UIAutomationClient")]
    [Arguments("UIAutomationProvider")]
    [Arguments("ReachFramework")]
    [Arguments("System.Printing")]
    [Arguments("PresentationFramework.Aero")]
    [Arguments("PresentationFramework.Aero2")]
    [Arguments("PresentationFramework.AeroLite")]
    [Arguments("PresentationFramework.Classic")]
    [Arguments("PresentationFramework.Luna")]
    [Arguments("PresentationFramework.Royale")]
    public void ActualOwnerArchivePolicyRejectsMalformedPayloadSets(string owner)
    {
        var input = Input;
        var inspect = LoadActor(input.InspectActor);
        string id = "RPF." + owner;
        string canonical = "lib/net10.0/" + owner + ".dll";
        using var actual = ZipFile.OpenRead(input.Owners[owner].Package);
        var rows = new List<object>();
        foreach (string mutation in new[] { "duplicate", "ref", "tools", "runtime", "uppercase-extension", "wrong-owner-path", "missing", "unexpected-framework" })
        {
            using var memory = new MemoryStream();
            using var changed = new ZipArchive(memory, ZipArchiveMode.Update, true);
            foreach (var entry in actual.Entries)
            {
                if (mutation == "missing" && entry.FullName == canonical) continue;
                using var source = entry.Open();
                using var destination = changed.CreateEntry(entry.FullName).Open();
                source.CopyTo(destination);
            }

            string? extra = mutation switch
            {
                "duplicate" => canonical,
                "ref" => "ref/net10.0/" + owner + ".dll",
                "tools" => "tools/net10.0/" + owner + ".dll",
                "runtime" => "runtimes/win-x64/lib/net10.0/" + owner + ".dll",
                "uppercase-extension" => "lib/net10.0/" + owner + ".DLL",
                "wrong-owner-path" => "lib/net10.0/WindowsBase.dll",
                "unexpected-framework" => "lib/net7.0/" + owner + ".dll",
                _ => null,
            };
            if (extra is not null)
            {
                using var source = actual.GetEntry(canonical)!.Open();
                using var destination = changed.CreateEntry(extra).Open();
                source.CopyTo(destination);
            }

            Exception? failure = null;
            try { Invoke(inspect, "RPF.Tools.InspectPackages+PackagePayloadInspector", "Validate", [changed, id, "0.1.1", false, new List<string>()]); }
            catch (InvalidDataException error) { failure = error; }
            string expected = mutation switch
            {
                "missing" => id + " must contain exactly one canonical DLL for each of net8.0, net9.0, net10.0 and net11.0.",
                "wrong-owner-path" => "Unexpected enum owner assembly identity or payload path: " + extra + ".",
                _ => "Unexpected or duplicate enum owner DLL in " + id + ": " + extra + ".",
            };
            Require(failure?.Message == expected, mutation + ": actual payload entry point did not enforce complete owner archive policy: " + failure);
            rows.Add(new { mutation, extra, error = failure!.Message });
        }
        Record("archive-policy-" + owner, new { actualPackage = input.Owners[owner].Package, mutations = rows, fixture = "Actual package copies with one archive-level mutation each; no complete-feed claim" });
    }

    /// <summary>Rejects an actually incomplete package set before any signing or publishing credentials.</summary>
    [Test]
    public void ActualOwnerPackagesAreRejectedAsIncompleteRelease()
    {
        var input = Input;
        var directory = Directory.CreateTempSubdirectory("next-enum-release-");
        try
        {
            foreach (string owner in Owners) File.Copy(input.Owners[owner].Package, Path.Combine(directory.FullName, "RPF." + owner + ".nupkg"));
            Exception? failure = null;
            try { Invoke(LoadActor(input.ReleaseActor), "RPF.Tools.Release", "Packages", [directory.FullName, "0.1.1"]); }
            catch (InvalidDataException error) { failure = error; }
            Require(failure?.Message == "Release requires exactly thirty-three first-party NuGet packages.", "Incomplete actual set must be rejected by package-count policy.");
            Record("incomplete-release", new { actualPackageCount = Owners.Length, expectedPackageCount = 33, error = failure!.Message, completeFeedClaim = false });
        }
        finally { directory.Delete(true); }
    }

    /// <summary>Exercises new name-policy branches against exact names and independent near misses.</summary>
    [Test]
    public void ActualPredicatesHavePositiveAndNegativeOwnerCases()
    {
        var input = Input;
        var inspect = LoadActor(input.InspectActor);
        var release = LoadActor(input.ReleaseActor);
        foreach (string owner in Owners)
        {
            Require(!(bool)Invoke(inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "IsSupportedAssemblyName", [owner])!, "New owner must require its strict package policy.");
            Probe(release, "RPF.Tools.Release", "IsCanonicalManagedPayload", owner + ".dll");
            Probe(inspect, "RPF.Tools.InspectPackages+EnumOwnerPackageInspector", "IsEnumOwnerPackageId", "RPF." + owner);
        }
        foreach (string existing in new[] { "WindowsBase.dll", "PresentationCore.dll", "PresentationFramework.dll", "System.Xaml.dll", "System.Windows.Controls.Ribbon.dll", "System.Windows.Input.Manipulations.dll", "UIAutomationTypes.dll" })
            Probe(release, "RPF.Tools.Release", "IsCanonicalManagedPayload", existing);
        Require((bool)Invoke(release, "RPF.Tools.Release", "IsCanonicalManagedPayload", ["RPF.Contract.dll"])!, "Existing RPF payload prefix must remain admitted.");
        using var memory = new MemoryStream();
        using var archive = new ZipArchive(memory, ZipArchiveMode.Update, true);
        // Empty archive is only an unrelated-ID guard probe, never presented as an actual package.
        Invoke(inspect, "RPF.Tools.InspectPackages+PackagePayloadInspector", "Validate", [archive, "RPF.Core", "0.1.1", false, new List<string>()]);
        string[] included = Owners.SelectMany(owner => new[] { "lib/net10.0/" + owner + ".dll", "tools/net10.0/" + owner + ".dll" }).ToArray();
        string[] excluded = Owners.SelectMany(owner => new[] { "content/" + owner + ".dll", "runtimes/win-x64/native/" + owner + ".dll", "lib/net10.0/" + owner + ".xml", "lib/net10.0/" + owner + ".Unknown.dll" }).Concat(["lib/net10.0/Unrelated.dll"]).ToArray();
        foreach (string path in included.Concat(excluded)) archive.CreateEntry(path);
        var selected = (IEnumerable<ZipArchiveEntry>)Invoke(release, "RPF.Tools.Release", "Payloads", [archive])!;
        Require(selected.Select(entry => entry.FullName).SequenceEqual(included), "Full release path policy differs.");
        Record("predicates", new { included, excluded });
    }

    /// <summary>Uses the public product host with actual canonical DLLs and observable Default-context fallback.</summary>
    [Test]
    [Arguments("UIAutomationClient")]
    [Arguments("UIAutomationProvider")]
    [Arguments("ReachFramework")]
    [Arguments("System.Printing")]
    [Arguments("PresentationFramework.Aero")]
    [Arguments("PresentationFramework.Aero2")]
    [Arguments("PresentationFramework.AeroLite")]
    [Arguments("PresentationFramework.Classic")]
    [Arguments("PresentationFramework.Luna")]
    [Arguments("PresentationFramework.Royale")]
    public void PublicLoaderAdmitsLocalOwnersAndFailsClosed(string owner)
    {
        var input = Input;
        string payload = Path.GetFullPath(input.Owners[owner].Owner);
        Require(AssemblyName.GetAssemblyName(payload).FullName == Identity(owner), "Stage canonical actual owner bytes.");
        var preload = AssemblyLoadContext.Default.LoadFromAssemblyPath(payload);
        Require(preload.FullName == Identity(owner), "Default preload differs.");
        var work = Directory.CreateTempSubdirectory("next-enum-loader-");
        var rows = new List<object>();
        try
        {
            Case("local-canonical", Identity(owner), present: true);
            Case("local-simple", owner, present: true);
            Case("resolver-only", Identity(owner), present: true, mapped: true);
            Case("local-precedes-resolver", Identity(owner), present: true, mapped: true, local: true);
            Case("missing-canonical", Identity(owner), portableMissing: true);
            Case("missing-simple", owner, portableMissing: true);
            Case("missing-lowercase", owner.ToLowerInvariant(), portableMissing: true);
            Case("missing-uppercase", owner.ToUpperInvariant(), portableMissing: true);
            foreach (string existing in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Controls.Ribbon", "System.Windows.Input.Manipulations", "UIAutomationTypes", "System.Windows.Extensions", "SYSTEM.WINDOWS.EXTENSIONS", "RPF.Missing" })
                Case("existing-portable-" + existing, existing, portableMissing: true);
            Case("framework-fallback", "System.Text.Json", framework: true);
            foreach (string request in new[] { owner + ".Unknown", owner.ToUpperInvariant() + ".Unknown", "Unrelated.Missing" }) Case("unknown-" + request, request);
            // Probe every character, so length/character branches introduced by constant-pattern lowering are exercised.
            foreach (int index in Enumerable.Range(0, owner.Length))
            {
                string near = owner[..index] + (owner[index] == 'X' ? 'Y' : 'X') + owner[(index + 1)..];
                Case("near-" + index, near);
            }
        }
        finally { Record("loader-" + owner, rows); work.Delete(true); }

        void Case(string label, string request, bool present = false, bool mapped = false, bool local = false, bool portableMissing = false, bool framework = false)
        {
            string directory = Path.Combine(work.FullName, rows.Count.ToString("D3", System.Globalization.CultureInfo.InvariantCulture));
            Directory.CreateDirectory(directory);
            string application = Path.Combine(directory, "NextEnumAdmissionCaller.dll");
            string observation = Path.Combine(directory, "observation.json");
            File.Copy(input.Caller, application);
            if (present)
            {
                if (mapped)
                {
                    Directory.CreateDirectory(Path.Combine(directory, "mapped"));
                    File.Copy(payload, Path.Combine(directory, "mapped", owner + ".dll"));
                }
                if (!mapped || local) File.Copy(payload, Path.Combine(directory, owner + ".dll"));
            }
            File.WriteAllText(Path.ChangeExtension(application, ".deps.json"), Deps(owner, mapped).ToJsonString());
            string? resolved = new AssemblyDependencyResolver(application).ResolveAssemblyToPath(new AssemblyName(Identity(owner)));
            Require(resolved == (mapped ? Path.Combine(directory, "mapped", owner + ".dll") : null), label + ": resolver fixture differs.");
            string? oldRequest = Environment.GetEnvironmentVariable("NEXT_ENUM_REQUEST"), oldObservation = Environment.GetEnvironmentVariable("NEXT_ENUM_OBSERVATION");
            Exception? failure = null;
            int? result = null;
            try
            {
                Environment.SetEnvironmentVariable("NEXT_ENUM_REQUEST", request);
                Environment.SetEnvironmentVariable("NEXT_ENUM_OBSERVATION", observation);
                try { result = WpfCompatibilityHost.Run(application, "NextEnumAdmissionCaller.Entry", "Main"); }
                catch (Exception error) { failure = error; }
            }
            finally
            {
                Environment.SetEnvironmentVariable("NEXT_ENUM_REQUEST", oldRequest);
                Environment.SetEnvironmentVariable("NEXT_ENUM_OBSERVATION", oldObservation);
            }
            rows.Add(new { label, request, result, error = failure?.ToString(), observation = File.Exists(observation) ? JsonNode.Parse(File.ReadAllText(observation)) : null });
            if (!present && !framework)
            {
                Require(failure is FileNotFoundException && failure.ToString().Contains("portable WPF runtime dependency is missing", StringComparison.Ordinal) == portableMissing && !File.Exists(observation), label + ": missing-owner policy differs: " + failure);
                return;
            }
            Require(failure is null && result == 31, label + ": public host failed: " + failure);
            using var document = JsonDocument.Parse(File.ReadAllText(observation));
            var observed = document.RootElement;
            Require(observed.GetProperty("processId").GetInt32() == Environment.ProcessId && observed.GetProperty("sameApplicationContext").GetBoolean() != framework && observed.GetProperty("defaultContext").GetBoolean() == framework, label + ": context/process differs.");
            if (!present) return;
            string expectedPath = Path.Combine(directory, mapped && !local ? "mapped/" + owner + ".dll" : owner + ".dll");
            Require(observed.GetProperty("identity").GetString() == Identity(owner) && observed.GetProperty("path").GetString() == expectedPath && observed.GetProperty("mvid").GetGuid() == Mvid(payload), label + ": real owner identity/path/MVID differs.");
        }
    }

    /// <summary>Mutates independent identity fields from real owner metadata to cover strict rejection branches.</summary>
    [Test]
    [Arguments("UIAutomationClient")]
    [Arguments("UIAutomationProvider")]
    [Arguments("ReachFramework")]
    [Arguments("System.Printing")]
    [Arguments("PresentationFramework.Aero")]
    [Arguments("PresentationFramework.Aero2")]
    [Arguments("PresentationFramework.AeroLite")]
    [Arguments("PresentationFramework.Classic")]
    [Arguments("PresentationFramework.Luna")]
    [Arguments("PresentationFramework.Royale")]
    public void ActualStrictPolicyRejectsIndependentIdentityChanges(string owner)
    {
        var input = Input;
        var inspect = LoadActor(input.InspectActor);
        using var stream = File.OpenRead(input.Owners[owner].Owner);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var actual = reader.GetAssemblyDefinition();
        string name = reader.GetString(actual.Name);
        byte[] key = reader.GetBlobBytes(actual.PublicKey);
        Require(name == owner && reader.GetString(actual.Culture).Length == 0, "Seed must be the actual canonical owner.");
        var rows = new List<object>();
        foreach (string mutation in new[] { "name", "version", "culture", "key", "flag", "retargetable", "windows-runtime", "path" })
        {
            // Metadata-only negative fixtures derive every unchanged field from the actual DLL.
            // These are guard probes, never claimed as built or signed package payloads.
            var builder = new MetadataBuilder();
            var module = reader.GetModuleDefinition();
            builder.AddModule(module.Generation, builder.GetOrAddString(reader.GetString(module.Name)), builder.GetOrAddGuid(reader.GetGuid(module.Mvid)), default, default);
            byte[] fixtureKey = (byte[])key.Clone();
            if (mutation == "key") fixtureKey[^1] ^= 1;
            builder.AddAssembly(
                builder.GetOrAddString(mutation == "name" ? name + ".Unknown" : name),
                mutation == "version" ? new Version(9, 0, 0, 0) : actual.Version,
                mutation == "culture" ? builder.GetOrAddString("en-US") : default,
                builder.GetOrAddBlob(fixtureKey),
                mutation switch
                {
                    "flag" => actual.Flags & ~AssemblyFlags.PublicKey,
                    "retargetable" => actual.Flags | AssemblyFlags.Retargetable,
                    "windows-runtime" => actual.Flags | AssemblyFlags.WindowsRuntime,
                    _ => actual.Flags,
                },
                actual.HashAlgorithm);
            var image = new BlobBuilder();
            new MetadataRootBuilder(builder).Serialize(image, 0, 0);
            using var provider = MetadataReaderProvider.FromMetadataImage(ImmutableArray.CreateRange(image.ToArray()));
            var metadata = provider.GetMetadataReader();
            using var memory = new MemoryStream();
            using var archive = new ZipArchive(memory, ZipArchiveMode.Update, true);
            string path = (mutation == "path" ? "tools/" : "lib/") + "net10.0/" + owner + ".dll";
            var entry = archive.CreateEntry(path);
            Exception? failure = null;
            try { Invoke(inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "ValidateEnumOwner", [entry, metadata, metadata.GetString(metadata.GetAssemblyDefinition().Name), owner]); }
            catch (InvalidDataException error) { failure = error; }
            Require(failure?.Message == "Unexpected enum owner assembly identity or payload path: " + path + ".", mutation + ": strict actual policy did not reject changed identity/path.");
            rows.Add(new { mutation, path, error = failure!.Message });
        }
        // Also exercise the full entry point, with genuine DLL bytes under the wrong owner's package ID.
        string wrongPackage = "RPF." + Owners.First(candidate => candidate != owner);
        using var bytes = new MemoryStream();
        using var zip = new ZipArchive(bytes, ZipArchiveMode.Update, true);
        var realEntry = zip.CreateEntry("lib/net10.0/" + owner + ".dll");
        using (var destination = realEntry.Open()) { stream.Position = 0; stream.CopyTo(destination); }
        Exception? wrongOwner = null;
        try { Invoke(inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "Validate", [realEntry, wrongPackage]); }
        catch (InvalidDataException error) { wrongOwner = error; }
        Require(wrongOwner is not null, "Real DLL must not pass a different canonical owner package policy.");
        Record("strict-policy-" + owner, new { actualOwner = input.Owners[owner].Owner, metadataOnlyNegativeFixtures = rows, wrongPackage });
    }

    private static JsonObject Deps(string owner, bool mapped)
    {
        const string target = ".NETCoreApp,Version=v10.0";
        var root = JsonNode.Parse("""
            {"runtimeTarget":{"name":".NETCoreApp,Version=v10.0","signature":""},"compilationOptions":{},"targets":{".NETCoreApp,Version=v10.0":{"NextEnumAdmissionCaller/1.0.0":{"runtime":{"NextEnumAdmissionCaller.dll":{}}}}},"libraries":{"NextEnumAdmissionCaller/1.0.0":{"type":"project","serviceable":false,"sha512":""}}}
            """)!.AsObject();
        if (mapped)
        {
            var targets = root["targets"]![target]!.AsObject();
            targets["NextEnumAdmissionCaller/1.0.0"]!["dependencies"] = new JsonObject { [owner] = "10.0.0.0" };
            targets[owner + "/10.0.0.0"] = new JsonObject { ["runtimeTargets"] = new JsonObject { ["mapped/" + owner + ".dll"] = new JsonObject { ["rid"] = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier, ["assetType"] = "runtime" } } };
            root["libraries"]![owner + "/10.0.0.0"] = new JsonObject { ["type"] = "project", ["serviceable"] = false, ["sha512"] = "" };
        }
        return root;
    }

    private static void Probe(Assembly actor, string type, string method, string accepted)
    {
        Require((bool)Invoke(actor, type, method, [accepted])!, method + " rejected " + accepted);
        foreach (int index in Enumerable.Range(0, accepted.Length))
        {
            string near = accepted[..index] + (accepted[index] == 'X' ? 'Y' : 'X') + accepted[(index + 1)..];
            Require(!(bool)Invoke(actor, type, method, [near])!, method + " admitted " + near);
        }
        foreach (string rejected in new[] { "", accepted.ToUpperInvariant(), accepted + ".Unknown", "Unrelated", "RPF", "rpf.Contract" })
            Require(!(bool)Invoke(actor, type, method, [rejected])!, method + " admitted " + rejected);
    }

    private static Assembly LoadActor(string path)
    {
        path = Path.GetFullPath(path);
        var actor = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Require(actor.Location == path && actor.ManifestModule.ModuleVersionId == Mvid(path), "Wrong actual actor.");
        return actor;
    }
    private static Guid Mvid(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
    }
    private static object? Invoke(Assembly actor, string type, string method, object?[] arguments)
    {
        try { return actor.GetType(type, true)!.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, arguments); }
        catch (TargetInvocationException error) when (error.InnerException is not null) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Record(string name, object value)
    {
        string output = Environment.GetEnvironmentVariable("NEXT_ENUM_OBSERVATIONS") ?? throw new InvalidOperationException("Fresh observation directory required.");
        Directory.CreateDirectory(output);
        using var stream = new FileStream(Path.Combine(output, name + ".json"), FileMode.CreateNew);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }
    public sealed record Payload(string Package, string Owner);
    public sealed record Inputs(string Repository, Dictionary<string, Payload> Owners, string Caller, string InspectActor, string ReleaseActor);
}
