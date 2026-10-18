using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using RPF.BuildTools;
using RPF.Wpf.Compatibility;

/// <summary>Exercises one owner admission contract on root-built actual actors and archives.</summary>
[NotInParallel]
public sealed class AdmissionCases
{
    private const string Owner = "UIAutomationTypes";
    private const string Identity = "UIAutomationTypes, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    private const string PackageId = "RPF.UIAutomationTypes";
    private static Inputs Input => JsonSerializer.Deserialize<Inputs>(File.ReadAllText(Environment.GetEnvironmentVariable("UIA_ADMISSION_INPUTS") ?? throw new InvalidOperationException("Root-prepared actual inputs required.")))!;
    private static Assembly Inspect => LoadActor(Input.InspectActor);
    private static Assembly Release => LoadActor(Input.ReleaseActor);

    /// <summary>Checks the actual new archive with the actual inspection policy and release selection.</summary>
    [Test]
    public void ActualNewPackageHasOneCanonicalPayloadPerFramework()
    {
        var input = Input;
        Require(PackageProjectMap.PackageIds.Count == 23 && PackageProjectMap.PackageIds.Distinct(StringComparer.Ordinal).Count() == 23, "Packaging map must have 23 distinct IDs.");
        Require(PackageProjectMap.PackageIds.Count(id => id == PackageId) == 1 && PackageProjectMap.GetProjectPath(PackageId) == "src/RPF.UIAutomationTypes/RPF.UIAutomationTypes.csproj", "Packaging map must select the real leaf project.");
        var expectedField = Inspect.GetType("RPF.Tools.InspectPackages+PackageInspectionRunner", true)!.GetField("ExpectedIds", BindingFlags.Static | BindingFlags.NonPublic)!;
        var ids = (HashSet<string>)expectedField.GetValue(null)!;
        Require(ids.Count == 23 && ids.Contains(PackageId), "Actual inspection package catalog must admit the new ID.");
        var remaining = new HashSet<string>(ids, StringComparer.Ordinal);
        object?[] identityArgs = [remaining, PackageId, "0.1.1", null];
        Invoke(Inspect, "RPF.Tools.InspectPackages+PackageCatalog", "ValidateIdentity", identityArgs);
        Require(!remaining.Contains(PackageId) && (string)identityArgs[3]! == "0.1.1", "Actual catalog did not consume the new identity.");

        using var archive = ZipFile.OpenRead(input.Package);
        var metadata = (System.Xml.Linq.XElement)Invoke(Inspect, "RPF.Tools.InspectPackages+PackageMetadataReader", "Read", [archive])!;
        Require(metadata.Element(metadata.Name.Namespace + "id")?.Value == PackageId, "Use the actual new nupkg, not a filename substitute.");
        string[] expected = ["lib/net8.0/UIAutomationTypes.dll", "lib/net9.0/UIAutomationTypes.dll", "lib/net10.0/UIAutomationTypes.dll", "lib/net11.0/UIAutomationTypes.dll"];
        Require(archive.Entries.Where(entry => entry.FullName.EndsWith(".dll", StringComparison.Ordinal)).Select(entry => entry.FullName).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)), "Archive must contain precisely the four canonical managed DLLs.");
        foreach (string path in expected)
        {
            var entry = archive.GetEntry(path)!;
            Require(archive.GetEntry(Path.ChangeExtension(path, ".xml")) is not null, "Each framework needs its XML documentation.");
            Invoke(Inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "Validate", [entry, PackageId]);
            using var bytes = new MemoryStream();
            using (var stream = entry.Open()) stream.CopyTo(bytes);
            if (path == "lib/net10.0/UIAutomationTypes.dll")
                Require(System.Security.Cryptography.SHA256.HashData(bytes.ToArray()).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(input.Owner))), "Loader owner must be the exact net10.0 package payload.");
            using var pe = new PEReader(new MemoryStream(bytes.ToArray()));
            var reader = pe.GetMetadataReader();
            var assembly = reader.GetAssemblyDefinition();
            Require(reader.GetString(assembly.Name) == Owner && assembly.Version == new Version(10, 0, 0, 0) && reader.GetString(assembly.Culture).Length == 0, "Actual package assembly identity differs.");
            Require(reader.GetBlobBytes(assembly.PublicKey).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(input.Repository, "build/keys/microsoft-wpf-public.snk"))) && (assembly.Flags & AssemblyFlags.PublicKey) != 0, "Actual package public key differs.");
        }
        Invoke(Inspect, "RPF.Tools.InspectPackages+ManagedFrameworkInspector", "Validate", [archive, PackageId]);
        Invoke(Inspect, "RPF.Tools.InspectPackages+PackagePayloadInspector", "Validate", [archive, PackageId, "0.1.1", false, new List<string>()]);
        Require(archive.Entries.All(entry => !entry.FullName.StartsWith("runtimes/", StringComparison.Ordinal)), "Leaf enum package has an unexpected runtime payload.");
        Require(archive.GetEntry("licenses/DOTNET-WPF-LICENSE.txt") is not null && archive.GetEntry("licenses/NOTICE.txt") is not null, "Pinned-source licensing files are required.");
        var cwd = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = input.Repository;
            Invoke(Inspect, "RPF.Tools.InspectPackages+PackageLicensingInspector", "Validate", [archive, metadata]);
            Invoke(Inspect, "RPF.Tools.InspectPackages+PackageReadmeInspector", "Validate", [archive, metadata, PackageId]);
        }
        finally { Environment.CurrentDirectory = cwd; }
        var selected = (IEnumerable<ZipArchiveEntry>)Invoke(Release, "RPF.Tools.Release", "Payloads", [archive])!;
        Require(selected.Select(entry => entry.FullName).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)), "Release must select all four real canonical owner DLLs.");
        Record("actual-package", new { package = input.Package, selected = expected });
    }

    /// <summary>Rejects archive-level changes to actual package bytes through the real payload entry point.</summary>
    [Test]
    [Arguments("duplicate")]
    [Arguments("ref")]
    [Arguments("tools")]
    [Arguments("runtime")]
    [Arguments("uppercase-extension")]
    [Arguments("wrong-owner-path")]
    [Arguments("missing")]
    [Arguments("unexpected-framework")]
    public void ActualPackageArchiveMutationsFail(string mutation)
    {
        const string canonical = "lib/net10.0/UIAutomationTypes.dll";
        var input = Input;
        using var actual = ZipFile.OpenRead(input.Package);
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
            "ref" => "ref/net10.0/UIAutomationTypes.dll",
            "tools" => "tools/net10.0/UIAutomationTypes.dll",
            "runtime" => "runtimes/win-x64/lib/net10.0/UIAutomationTypes.dll",
            "uppercase-extension" => "lib/net10.0/UIAutomationTypes.DLL",
            "wrong-owner-path" => "lib/net10.0/WindowsBase.dll",
            "unexpected-framework" => "lib/net7.0/UIAutomationTypes.dll",
            _ => null,
        };
        if (extra is not null)
        {
            using var source = actual.GetEntry(canonical)!.Open();
            using var destination = changed.CreateEntry(extra).Open();
            source.CopyTo(destination);
        }

        Exception? failure = null;
        try { Invoke(Inspect, "RPF.Tools.InspectPackages+PackagePayloadInspector", "Validate", [changed, PackageId, "0.1.1", false, new List<string>()]); }
        catch (InvalidDataException error) { failure = error; }
        string expected = mutation == "missing"
            ? "UI Automation package must contain exactly one canonical DLL for each of net8.0, net9.0, net10.0 and net11.0."
            : "Unexpected or duplicate UI Automation DLL entry: " + extra + ".";
        Require(failure?.Message == expected, mutation + ": actual payload entry point did not enforce complete owner archive policy: " + failure);
        Record("archive-policy-" + mutation, new { actualPackage = input.Package, mutation, extra, error = failure!.Message, fixture = "Actual package copy with one archive-level mutation; no complete-feed claim" });
    }

    /// <summary>Exercises the owner guard without claiming the fixture is a real package of another identity.</summary>
    [Test]
    public void ArchivePolicyLeavesOtherPackagePoliciesUnchanged()
    {
        using var archive = ZipFile.OpenRead(Input.Package);
        Invoke(Inspect, "RPF.Tools.InspectPackages+PackagePayloadInspector", "Validate", [archive, "RPF.Core", "0.1.1", false, new List<string>()]);
        Record("archive-policy-other-owner", new { actualPackage = Input.Package, guardProbeOnly = true, probePackageId = "RPF.Core" });
    }

    /// <summary>Admits the actual new package in the complete manifest-only release catalog.</summary>
    [Test]
    public void ActualReleaseCatalogAdmitsNewPackageBeforeCredentials()
    {
        var input = Input;
        var directory = Directory.CreateTempSubdirectory("uia-admission-release-");
        try
        {
            using var actual = ZipFile.OpenRead(input.Package);
            var specification = actual.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
            using var stream = specification.Open();
            var document = System.Xml.Linq.XDocument.Load(stream);
            string version = document.Descendants().Single(element => element.Name.LocalName == "version").Value;
            foreach (string id in PackageProjectMap.PackageIds)
            {
                string path = Path.Combine(directory.FullName, id + ".nupkg");
                if (id == PackageId) { File.Copy(input.Package, path); continue; }
                using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
                using var writer = new StreamWriter(archive.CreateEntry(id + ".nuspec").Open());
                var metadata = new System.Xml.Linq.XElement("package", new System.Xml.Linq.XElement("metadata", new System.Xml.Linq.XElement("id", id), new System.Xml.Linq.XElement("version", version)));
                writer.Write(metadata.ToString());
            }
            var selected = (string[])Invoke(Release, "RPF.Tools.Release", "Packages", [directory.FullName, version])!;
            Require(selected.Length == 23 && selected.Count(path => Path.GetFileName(path) == PackageId + ".nupkg") == 1, "Actual release catalog did not admit precisely one new package.");
            File.Delete(Path.Combine(directory.FullName, PackageId + ".nupkg"));
            Exception? missingPackage = null;
            try { Invoke(Release, "RPF.Tools.Release", "Packages", [directory.FullName, version]); }
            catch (InvalidDataException error) { missingPackage = error; }
            Require(missingPackage?.Message == "Release requires exactly twenty-three first-party NuGet packages.", "Release must reject a catalog missing the new owner before credentials.");
            Record("release-catalog", new { version, actualNewPackage = input.Package, count = selected.Length, otherPackages = "manifest-only fixtures; no signed-feed or publishing claim" });
        }
        finally { directory.Delete(true); }
    }

    /// <summary>Covers actual changed name predicates with supported names and independent near misses.</summary>
    [Test]
    public void ActualInspectionAndReleasePredicatesAdmitExactOwnerNames()
    {
        string[] inspected = ["RPF.Contract", "PresentationCore", "PresentationFramework", "WindowsBase", "System.Xaml", Owner];
        string[] released = ["RPF.Contract.dll", "WindowsBase.dll", "PresentationCore.dll", "PresentationFramework.dll", "System.Xaml.dll", "System.Windows.Controls.Ribbon.dll", "System.Windows.Input.Manipulations.dll", Owner + ".dll"];
        Probe(Inspect, "RPF.Tools.InspectPackages+ManagedAssemblyInspector", "IsSupportedAssemblyName", inspected);
        Probe(Release, "RPF.Tools.Release", "IsCanonicalManagedPayload", released);
        // The full release path policy must still reject non-managed locations and unrelated DLLs.
        string[] included = ["lib/net10.0/UIAutomationTypes.dll", "tools/net10.0/UIAutomationTypes.dll"];
        string[] excluded = ["content/UIAutomationTypes.dll", "runtimes/win-x64/native/UIAutomationTypes.dll", "lib/net10.0/UIAutomationTypes.xml", "lib/net10.0/Unrelated.dll"];
        using var memory = new MemoryStream();
        using var archive = new ZipArchive(memory, ZipArchiveMode.Update, true);
        foreach (string path in included.Concat(excluded)) archive.CreateEntry(path);
        var selected = (IEnumerable<ZipArchiveEntry>)Invoke(Release, "RPF.Tools.Release", "Payloads", [archive])!;
        Require(selected.Select(entry => entry.FullName).SequenceEqual(included), "Actual release payload path selection differs.");
        Record("predicate-contract", new { inspected, released, included, excluded });
    }

    /// <summary>Uses the unchanged genuine-compiled caller through the public actual product host.</summary>
    [Test]
    public void ActualPortableLoaderAdmitsLocalOwnerAndFailsClosed()
    {
        var input = Input;
        Require(AssemblyName.GetAssemblyName(input.Owner).FullName == Identity, "Stage the actual candidate owner.");
        // A genuine candidate owner in Default makes accidental fallback observable.
        var defaultOwner = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(input.Owner));
        Require(defaultOwner.FullName == Identity, "The real candidate Default preload must retain its canonical identity.");
        var work = Directory.CreateTempSubdirectory("uia-admission-");
        var rows = new List<object>();
        try
        {
            Case("local-canonical", Identity, Owner);
            Case("local-simple", Owner, Owner);
            Case("resolver-only", Identity, Owner, mapped: true);
            Case("local-precedes-resolver", Identity, Owner, mapped: true, local: true);
            string[] portable = ["WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Controls.Ribbon", "System.Windows.Input.Manipulations", Owner, "System.Windows.Extensions", "SYSTEM.WINDOWS.EXTENSIONS", "RPF.Contract"];
            foreach (string name in portable) Case("missing-" + name, name, missing: true, portableMissing: true);
            foreach (string name in new[] { "uiautomationtypes", "UIAUTOMATIONTYPES" }) Case("missing-" + name, name, missing: true, portableMissing: true);
            Case("framework-fallback", "System.Text.Json", defaultContext: true);
            foreach (string name in new[] { "Unrelated.Missing", "RPF", "rpf.Missing", Owner + ".Unknown", "System.Windows.Controls.Ribbon.Unknown", "SYSTEM.WINDOWS.INPUT.MANIPULATIONS.Unknown", "UIAUTOMATIONTYPES.Unknown" })
                Case("unrecognized-" + name, name, missing: true);
            // Constant-pattern lowering can introduce length/character branches.
            foreach (string known in portable.Take(7))
                foreach (int index in new[] { 0, known.Length / 2, known.Length - 1 })
                {
                    string near = known[..index] + "X" + known[(index + 1)..];
                    Case("near-" + near, near, missing: true);
                }
        }
        finally
        {
            Record("loader-contract", rows);
            work.Delete(true);
        }

        void Case(string label, string request, string? expectedOwner = null, bool mapped = false, bool local = false, bool missing = false, bool portableMissing = false, bool defaultContext = false)
        {
            string directory = Path.Combine(work.FullName, rows.Count.ToString("D3", System.Globalization.CultureInfo.InvariantCulture));
            Directory.CreateDirectory(directory);
            string application = Path.Combine(directory, "UIAutomationAdmissionCaller.dll");
            File.Copy(input.Caller, application);
            string observation = Path.Combine(directory, "observation.json");
            if (expectedOwner is not null)
            {
                File.Copy(input.GenuineCaller, Path.Combine(directory, "UiaEnumGenuineCaller.dll"));
                if (mapped)
                {
                    Directory.CreateDirectory(Path.Combine(directory, "mapped"));
                    File.Copy(input.Owner, Path.Combine(directory, "mapped", Owner + ".dll"));
                }
                if (!mapped || local) File.Copy(input.Owner, Path.Combine(directory, Owner + ".dll"));
            }
            File.WriteAllText(Path.ChangeExtension(application, ".deps.json"), Deps(mapped).ToJsonString());
            string? resolver = new AssemblyDependencyResolver(application).ResolveAssemblyToPath(new AssemblyName(Identity));
            Require(resolver == (mapped ? Path.Combine(directory, "mapped", Owner + ".dll") : null), label + ": resolver fixture differs.");
            string? priorRequest = Environment.GetEnvironmentVariable("UIA_ADMISSION_REQUEST"), priorObservation = Environment.GetEnvironmentVariable("UIA_ADMISSION_OBSERVATION");
            Exception? failure = null;
            int? result = null;
            try
            {
                Environment.SetEnvironmentVariable("UIA_ADMISSION_REQUEST", request);
                Environment.SetEnvironmentVariable("UIA_ADMISSION_OBSERVATION", observation);
                try { result = WpfCompatibilityHost.Run(application, "UIAutomationAdmissionCaller.Entry", "Main"); }
                catch (Exception error) { failure = error; }
            }
            finally
            {
                Environment.SetEnvironmentVariable("UIA_ADMISSION_REQUEST", priorRequest);
                Environment.SetEnvironmentVariable("UIA_ADMISSION_OBSERVATION", priorObservation);
            }
            rows.Add(new { label, request, result, exception = failure?.ToString(), observation = File.Exists(observation) ? JsonNode.Parse(File.ReadAllText(observation)) : null });
            if (missing)
            {
                Require(failure is FileNotFoundException && failure.ToString().Contains("portable WPF runtime dependency is missing", StringComparison.Ordinal) == portableMissing && !File.Exists(observation), label + ": incorrect fail-closed/fallback policy: " + failure);
                return;
            }
            Require(failure is null && result == 31, label + ": public host call failed: " + failure);
            using var document = JsonDocument.Parse(File.ReadAllText(observation));
            var observed = document.RootElement;
            Require(observed.GetProperty("processId").GetInt32() == Environment.ProcessId && observed.GetProperty("sameApplicationContext").GetBoolean() != defaultContext && observed.GetProperty("defaultContext").GetBoolean() == defaultContext, label + ": context or process differs.");
            if (expectedOwner is null) return;
            string expectedPath = Path.Combine(directory, mapped && !local ? "mapped/UIAutomationTypes.dll" : "UIAutomationTypes.dll");
            Require(observed.GetProperty("identity").GetString() == Identity && observed.GetProperty("path").GetString() == expectedPath && observed.GetProperty("mvid").GetGuid() == AssemblyNameMvid(input.Owner), label + ": actual canonical owner path/identity/MVID differs.");
            using var exercise = JsonDocument.Parse(observed.GetProperty("exercise").GetString()!);
            Require(exercise.RootElement.GetProperty("owner").GetString() == Identity && exercise.RootElement.GetProperty("path").GetString() == expectedPath && exercise.RootElement.GetProperty("observations").GetArrayLength() == 17, label + ": unchanged genuine caller did not bind all seventeen types to the same owner.");
        }
    }

    private static JsonObject Deps(bool mapped)
    {
        const string target = ".NETCoreApp,Version=v10.0";
        var root = JsonNode.Parse("""
            {"runtimeTarget":{"name":".NETCoreApp,Version=v10.0","signature":""},"compilationOptions":{},"targets":{".NETCoreApp,Version=v10.0":{"UIAutomationAdmissionCaller/1.0.0":{"runtime":{"UIAutomationAdmissionCaller.dll":{}}}}},"libraries":{"UIAutomationAdmissionCaller/1.0.0":{"type":"project","serviceable":false,"sha512":""}}}
            """)!.AsObject();
        if (mapped)
        {
            var targets = root["targets"]![target]!.AsObject();
            targets["UIAutomationAdmissionCaller/1.0.0"]!["dependencies"] = new JsonObject { [Owner] = "10.0.0.0" };
            targets[Owner + "/10.0.0.0"] = new JsonObject { ["runtimeTargets"] = new JsonObject { ["mapped/UIAutomationTypes.dll"] = new JsonObject { ["rid"] = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier, ["assetType"] = "runtime" } } };
            root["libraries"]![Owner + "/10.0.0.0"] = new JsonObject { ["type"] = "project", ["serviceable"] = false, ["sha512"] = "" };
        }
        return root;
    }

    private static void Probe(Assembly actor, string type, string method, string[] accepted)
    {
        Exception? nullFailure = null;
        try { Invoke(actor, type, method, [null]); }
        catch (NullReferenceException error) { nullFailure = error; }
        Require(nullFailure is not null, method + " must retain its null-input failure.");
        foreach (string value in accepted) Require((bool)Invoke(actor, type, method, [value])!, method + " rejected " + value);
        foreach (string value in accepted.Where(value => !value.StartsWith("RPF.", StringComparison.Ordinal)))
        {
            foreach (int index in Enumerable.Range(0, value.Length))
            {
                char replacement = value[index] == 'X' ? 'Y' : 'X';
                string near = value[..index] + replacement + value[(index + 1)..];
                Require(!(bool)Invoke(actor, type, method, [near])!, method + " admitted " + near);
            }
            Require(!(bool)Invoke(actor, type, method, [value.ToUpperInvariant()])!, method + " must retain ordinal matching.");
        }
        foreach (string value in new[] { "", "RPF", "rpf.Contract", "Unrelated", Owner + ".Unknown" }) Require(!(bool)Invoke(actor, type, method, [value])!, method + " admitted " + value);
    }

    private static Assembly LoadActor(string path)
    {
        path = Path.GetFullPath(path);
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Require(assembly.Location == path && assembly.ManifestModule.ModuleVersionId == AssemblyNameMvid(path), "Wrong actual actor path/MVID.");
        return assembly;
    }

    private static object? Invoke(Assembly actor, string type, string method, object?[] arguments)
    {
        try { return actor.GetType(type, true)!.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, arguments); }
        catch (TargetInvocationException error) when (error.InnerException is not null) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
    }
    private static Guid AssemblyNameMvid(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Record(string name, object value)
    {
        string output = Environment.GetEnvironmentVariable("UIA_ADMISSION_OBSERVATIONS") ?? throw new InvalidOperationException("Fresh external observation directory required.");
        Directory.CreateDirectory(output);
        using var stream = new FileStream(Path.Combine(output, name + ".json"), FileMode.CreateNew);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }

    public sealed record Inputs(string Repository, string Package, string Owner, string Caller, string GenuineCaller, string InspectActor, string ReleaseActor);
}
