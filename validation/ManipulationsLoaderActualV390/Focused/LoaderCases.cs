using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using RPF.Wpf.Compatibility;

[NotInParallel]
public sealed class LoaderCases
{
    private readonly List<object> _rows = [];
    private readonly string _fixture, _work;
    private int _sequence;
    private readonly HashSet<AssemblyLoadContext> _applicationContexts = [];

    public LoaderCases()
    {
        string manifestPath = Environment.GetEnvironmentVariable("MANIPULATIONS_V390_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        _fixture = manifest.RootElement.GetProperty("fixture").GetString()!;
        _work = (Environment.GetEnvironmentVariable("MANIPULATIONS_V390_OUTPUT") ?? throw new InvalidOperationException("External observation prefix required.")) + ".working";
    }

    [Test]
    public void ActualPublicPortableLoaderPredicate()
    {
        string manifestPath = Environment.GetEnvironmentVariable("MANIPULATIONS_V390_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("MANIPULATIONS_V390_OUTPUT") ?? throw new InvalidOperationException("External observation prefix required.");
        string manifestHash = Guard.Hash(manifestPath);
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
        ProcessLineage.Producer(manifestPath, output, typeof(LoaderCases).Assembly.Location);
        Guard.Require(_fixture == root.GetProperty("fixture").GetString() && _work == output + ".working", "Constructor inputs changed before the test.");
        Guard.Require(!Directory.Exists(_work), "Fresh external application tree required.");
        Directory.CreateDirectory(_work);
        _ = typeof(WpfCompatibilityHost).Assembly;
        void Audit()
        {
            Guard.Require(Guard.Hash(manifestPath) == manifestHash, "Launcher manifest changed.");
            Guard.Require(Guard.Hash(Path.Combine(_fixture, "manifest.json")) == root.GetProperty("fixtureManifestSha256").GetString(), "Fixture manifest changed.");
            foreach (var row in root.GetProperty("sources").EnumerateObject()) Guard.Require(Guard.Hash(row.Name) == row.Value.GetString(), "Source changed in flight: " + row.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                Guard.Require(Guard.Hash(binding.GetProperty("source").GetString()!) == binding.GetProperty("sha256").GetString(), "Original actual actor changed in flight.");
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                string runtime = binding.GetProperty("runtime").GetString()!;
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic && Path.GetFileName(assembly.Location) == Path.GetFileName(runtime)).ToArray();
                Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Actual loaded actor path/MVID differs: " + runtime);
            }
        }

        Audit();
        try
        {
            // A real, unmodified portable Manipulations loaded in Default makes the
            // app-local regression observable even without a Windows runtime.
            string defaultDirectory = NewDirectory("default-portable-manipulations");
            string defaultPath = Path.Combine(defaultDirectory, Proof.Owner + ".dll");
            File.Copy(Runtime(Proof.Owner), defaultPath);
            var defaultOwner = AssemblyLoadContext.Default.LoadFromAssemblyPath(defaultPath);
            Guard.Require(defaultOwner.FullName == Proof.Identity, "Default preload must have the real canonical identity.");
            _rows.Add(new { name = "real-default-preload", identity = defaultOwner.FullName, path = defaultOwner.Location, mvid = defaultOwner.ManifestModule.ModuleVersionId });

            Case("manipulations-local-full-canonical-request", Proof.Identity, Proof.Owner);
            Case("manipulations-local-simple-request", Proof.Owner, Proof.Owner);
            Case("manipulations-resolver-mapped-only", Proof.Identity, Proof.Owner, mapped: true);
            Case("manipulations-local-over-resolver-mapped", Proof.Identity, Proof.Owner, mapped: true, localOverride: true);
            foreach (string name in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Controls.Ribbon" }) Case("existing-local-" + name, name, name);
            Case("existing-rpf-prefix", "RPF.Core", "RPF.Core");
            Case("existing-genuine-extensions", "System.Windows.Extensions", "System.Windows.Extensions");
            Case("existing-genuine-extensions-ignore-case", "SYSTEM.WINDOWS.EXTENSIONS", "System.Windows.Extensions");

            // Known portable names must fail closed even though Default already
            // has a matching real owner. No fake genuine Windows DLL is used.
            foreach (string name in new[] { Proof.Owner, "System.Windows.Controls.Ribbon", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Extensions", "RPF.Core" })
                Case("missing-known-" + name, name, name, missing: true, portableMissing: true);

            Case("ordinary-framework-fallback", "System.Text.Json", expectedDefault: true);
            Case("unknown-missing", "V390.Unknown.Assembly", missing: true);
            Case("unknown-same-basename-file-is-insufficient", "V390.Unknown.Decoy", missing: true, sameBaseDecoy: true);
            Case("rpf-without-dot-is-unknown", "RPF", missing: true);
            Case("rpf-prefix-is-ordinal", "rpf.Missing", missing: true);
            Case("ribbon-prefix-is-not-owner", "System.Windows.Controls.Ribbon.Unknown", missing: true);
            Case("manipulations-prefix-is-not-owner", Proof.Owner + ".Unknown", missing: true);
            // With no deps mapping, a same-basename file is insufficient for
            // unknown names. Default fallback of a case variant is observable.
            Case("manipulations-case-is-ordinal", "SYSTEM.WINDOWS.INPUT.MANIPULATIONS", Proof.Owner, expectedDefault: true);
            // Same-length near misses also reach the false string comparisons
            // if this compiler lowers the constant pattern to length/character
            // dispatch. Every case still goes through the public host and ALC.
            foreach (string known in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Controls.Ribbon", Proof.Owner })
                foreach (int index in new[] { 0, known.Length / 2, known.Length - 1 })
                {
                    string near = known[..index] + "X" + known[(index + 1)..];
                    Case("same-length-near-miss-" + near, near, missing: true);
                }
            Case("reactiveui-default-policy", "ReactiveUI.Primitives.V390Missing", missing: true);
            Guard.Require(_rows.Count == 48, "All 47 public host calls and the separate real Default preload must complete.");
        }
        finally
        {
            try { Audit(); }
            finally
            {
                Guard.Save(output, new { processId = Environment.ProcessId, scope = "Public actual-product loader behavior for the changed predicate; no genuine Windows runtime claim.", rows = _rows });
                Guard.Save(output + ".audit.json", new { manifestSha256 = manifestHash, loaded = AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic).Select(assembly => new { path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, context = AssemblyLoadContext.GetLoadContext(assembly)?.Name }) });
            }
        }
    }

    private string Runtime(string name) => Path.Combine(_fixture, "runtime", name + ".dll");
    private string NewDirectory(string name)
    {
        string directory = Path.Combine(_work, (++_sequence).ToString("D3") + "-" + name);
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static JsonObject Deps(bool mapped)
    {
        const string target = ".NETCoreApp,Version=v10.0";
        var result = new JsonObject
        {
            ["runtimeTarget"] = new JsonObject { ["name"] = target, ["signature"] = "" },
            ["compilationOptions"] = new JsonObject(),
            ["targets"] = new JsonObject
            {
                [target] = new JsonObject
                {
                    [Proof.Caller + "/1.0.0"] = new JsonObject { ["dependencies"] = new JsonObject { ["System.Windows.Extensions"] = "10.0.0.0" }, ["runtime"] = new JsonObject { [Proof.Caller + ".dll"] = new JsonObject() } },
                    ["System.Windows.Extensions/10.0.0.0"] = new JsonObject { ["runtime"] = new JsonObject { ["System.Windows.Extensions.dll"] = new JsonObject() } },
                },
            },
            ["libraries"] = new JsonObject
            {
                [Proof.Caller + "/1.0.0"] = new JsonObject { ["type"] = "project", ["serviceable"] = false, ["sha512"] = "" },
                ["System.Windows.Extensions/10.0.0.0"] = new JsonObject { ["type"] = "reference", ["serviceable"] = false, ["sha512"] = "" },
            },
        };
        if (mapped)
        {
            var targets = result["targets"]![target]!.AsObject();
            targets[Proof.Caller + "/1.0.0"]!["dependencies"]![Proof.Owner] = "10.0.0.0";
            // Ordinary project runtime assets are probed by basename at app root.
            // RID-specific assets preserve their relative subdirectory in host probing.
            targets[Proof.Owner + "/10.0.0.0"] = new JsonObject { ["runtimeTargets"] = new JsonObject { ["mapped/" + Proof.Owner + ".dll"] = new JsonObject { ["rid"] = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier, ["assetType"] = "runtime" } } };
            result["libraries"]![Proof.Owner + "/10.0.0.0"] = new JsonObject { ["type"] = "project", ["serviceable"] = false, ["sha512"] = "" };
        }
        return result;
    }

    private void Case(string name, string request, string? owner = null, bool missing = false, bool portableMissing = false, bool expectedDefault = false, bool mapped = false, bool localOverride = false, bool sameBaseDecoy = false)
    {
        string directory = NewDirectory(name);
        string application = Path.Combine(directory, Proof.Caller + ".dll");
        File.Copy(Path.Combine(_fixture, "caller", Proof.Caller + ".dll"), application);
        foreach (string input in Directory.GetFiles(Path.Combine(_fixture, "runtime"), "*.dll"))
            if (!(missing && Path.GetFileNameWithoutExtension(input) == owner) && !(mapped && Path.GetFileNameWithoutExtension(input) == owner)) File.Copy(input, Path.Combine(directory, Path.GetFileName(input)));
        if (mapped)
        {
            Directory.CreateDirectory(Path.Combine(directory, "mapped"));
            File.Copy(Runtime(owner!), Path.Combine(directory, "mapped", owner + ".dll"));
            if (localOverride) File.Copy(Runtime(owner!), Path.Combine(directory, owner + ".dll"));
        }
        if (sameBaseDecoy) File.Copy(Runtime(Proof.Owner), Path.Combine(directory, request + ".dll"));
        File.WriteAllText(Path.ChangeExtension(application, ".deps.json"), Deps(mapped).ToJsonString());
        string? resolverPath = new AssemblyDependencyResolver(application).ResolveAssemblyToPath(new AssemblyName(Proof.Identity));
        Guard.Require(resolverPath == (mapped ? Path.Combine(directory, "mapped", Proof.Owner + ".dll") : null), name + ": fixture public dependency resolver mapping differs before public host execution.");
        string callerOutput = Path.Combine(directory, "public-call.json");
        Environment.SetEnvironmentVariable("MANIPULATIONS_V390_REQUEST", request);
        Environment.SetEnvironmentVariable("MANIPULATIONS_V390_CALLER_OUTPUT", callerOutput);
        Exception? failure = null;
        int? result = null;
        try { result = WpfCompatibilityHost.Run(application, "ManipulationsLoaderCallerV390.Entry", "Main"); }
        catch (Exception error) { failure = error; }
        _rows.Add(new { name, request, owner, missing, portableMissing, expectedDefault, mapped, localOverride, resolverPath, result, exception = failure?.GetType().FullName, diagnostic = failure?.ToString(), application, observed = File.Exists(callerOutput) ? JsonNode.Parse(File.ReadAllText(callerOutput)) : null });
        if (missing)
        {
            Guard.Require(failure is FileNotFoundException, name + ": expected FileNotFoundException, got " + failure);
            Guard.Require(failure!.ToString().Contains("portable WPF runtime dependency is missing", StringComparison.Ordinal) == portableMissing, name + ": portable versus ordinary fallback policy differs.");
            Guard.Require(!File.Exists(callerOutput), name + ": failed request unexpectedly returned an owner.");
            return;
        }

        Guard.Require(failure is null && result == 32, name + ": public entry failed: " + failure);
        using var observation = JsonDocument.Parse(File.ReadAllText(callerOutput));
        var observed = observation.RootElement;
        Guard.Require(observed.GetProperty("processId").GetInt32() == Environment.ProcessId, name + ": caller process lineage differs.");
        var loadedCaller = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => !assembly.IsDynamic && assembly.Location == application);
        var applicationContext = AssemblyLoadContext.GetLoadContext(loadedCaller)!;
        Guard.Require(applicationContext != AssemblyLoadContext.Default && _applicationContexts.Add(applicationContext), name + ": isolated application context must be fresh.");
        Guard.Require(observed.GetProperty("defaultContext").GetBoolean() == expectedDefault && observed.GetProperty("sameApplicationContext").GetBoolean() != expectedDefault, name + ": wrong load context ownership.");
        if (expectedDefault)
        {
            if (owner == Proof.Owner)
            {
                var expected = AssemblyLoadContext.Default.Assemblies.Single(assembly => assembly.GetName().Name == Proof.Owner);
                Guard.Require(observed.GetProperty("path").GetString() == expected.Location && observed.GetProperty("identity").GetString() == Proof.Identity && observed.GetProperty("mvid").GetGuid() == expected.ManifestModule.ModuleVersionId, name + ": expected the separately preloaded Default owner.");
            }
            return;
        }
        if (owner is null) return;
        string actualPath = observed.GetProperty("path").GetString()!;
        string expectedPath = mapped && !localOverride ? Path.Combine(directory, "mapped", owner + ".dll") : Path.Combine(directory, owner + ".dll");
        Guard.Require(actualPath == expectedPath && Guard.Hash(actualPath) == Guard.Hash(Runtime(owner)) && observed.GetProperty("mvid").GetGuid().ToString() == Guard.Mvid(Runtime(owner)), name + ": app-local/mapped owner bytes/path/MVID differ from frozen actual product.");
        Guard.Require(observed.GetProperty("identity").GetString() == AssemblyName.GetAssemblyName(Runtime(owner)).FullName, name + ": owner identity differs.");
        if (owner == Proof.Owner) Guard.Require(observed.GetProperty("id").GetInt32() == 73 && observed.GetProperty("x").GetSingle() == 12.5F && observed.GetProperty("y").GetSingle() == -4.25F, name + ": public Manipulator2D result differs.");
    }
}
