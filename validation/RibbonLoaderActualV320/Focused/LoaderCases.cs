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

    public LoaderCases()
    {
        string manifestPath = Environment.GetEnvironmentVariable("RIBBON_V320_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        _fixture = manifest.RootElement.GetProperty("fixture").GetString()!;
        _work = (Environment.GetEnvironmentVariable("RIBBON_V320_OUTPUT") ?? throw new InvalidOperationException("External observation prefix required.")) + ".working";
    }

    [Test]
    public void ActualPublicPortableLoaderPredicate()
    {
        string manifestPath = Environment.GetEnvironmentVariable("RIBBON_V320_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("RIBBON_V320_OUTPUT") ?? throw new InvalidOperationException("External observation prefix required.");
        string manifestHash = Guard.Hash(manifestPath);
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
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
            // A real, unmodified portable Ribbon loaded in Default makes the
            // app-local regression observable even without a Windows runtime.
            string defaultDirectory = NewDirectory("default-portable-ribbon");
            string defaultPath = Path.Combine(defaultDirectory, "System.Windows.Controls.Ribbon.dll");
            File.Copy(Runtime("System.Windows.Controls.Ribbon"), defaultPath);
            var defaultRibbon = AssemblyLoadContext.Default.LoadFromAssemblyPath(defaultPath);
            Guard.Require(defaultRibbon.FullName == "System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "Default preload must have the real canonical identity.");
            _rows.Add(new { name = "real-default-preload", identity = defaultRibbon.FullName, path = defaultRibbon.Location, mvid = defaultRibbon.ManifestModule.ModuleVersionId });

            Case("ribbon-local-full-canonical-request", "System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "System.Windows.Controls.Ribbon");
            Case("ribbon-local-simple-request", "System.Windows.Controls.Ribbon", "System.Windows.Controls.Ribbon");
            foreach (string name in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }) Case("existing-local-" + name, name, name);
            Case("existing-rpf-prefix", "RPF.Core", "RPF.Core");
            Case("existing-genuine-extensions", "System.Windows.Extensions", "System.Windows.Extensions");
            Case("existing-genuine-extensions-ignore-case", "SYSTEM.WINDOWS.EXTENSIONS", "System.Windows.Extensions");

            // Known portable names must fail closed even though Default already
            // has a matching real Ribbon. No fake genuine Windows DLL is used.
            foreach (string name in new[] { "System.Windows.Controls.Ribbon", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Extensions", "RPF.Core" })
                Case("missing-known-" + name, name, name, missing: true, portableMissing: true);

            Case("ordinary-framework-fallback", "System.Text.Json", expectedDefault: true);
            Case("unknown-missing", "V320.Unknown.Assembly", missing: true);
            Case("rpf-without-dot-is-unknown", "RPF", missing: true);
            Case("rpf-prefix-is-ordinal", "rpf.Missing", missing: true);
            Case("ribbon-prefix-is-not-owner", "System.Windows.Controls.Ribbon.Unknown", missing: true);
            // Same-length near misses also reach the false string comparisons
            // if this compiler lowers the constant pattern to length/character
            // dispatch. Every case still goes through the public host and ALC.
            foreach (string known in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "System.Windows.Controls.Ribbon" })
                foreach (int index in new[] { 0, known.Length / 2, known.Length - 1 })
                {
                    string near = known[..index] + "X" + known[(index + 1)..];
                    Case("same-length-near-miss-" + near, near, missing: true);
                }
            Case("reactiveui-default-policy", "ReactiveUI.Primitives.V320Missing", missing: true);
        }
        finally
        {
            try { Audit(); }
            finally
            {
                Guard.Save(output, new { scope = "Public actual-product loader behavior for the one changed predicate expression; no genuine Windows execution or Ribbon golden-count evidence.", rows = _rows });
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

    private static JsonObject Deps()
    {
        const string target = ".NETCoreApp,Version=v10.0";
        return new JsonObject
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
    }

    private void Case(string name, string request, string? owner = null, bool missing = false, bool portableMissing = false, bool expectedDefault = false)
    {
        string directory = NewDirectory(name);
        string application = Path.Combine(directory, Proof.Caller + ".dll");
        File.Copy(Path.Combine(_fixture, "caller", Proof.Caller + ".dll"), application);
        foreach (string input in Directory.GetFiles(Path.Combine(_fixture, "runtime"), "*.dll"))
            if (!(missing && Path.GetFileNameWithoutExtension(input) == owner)) File.Copy(input, Path.Combine(directory, Path.GetFileName(input)));
        File.WriteAllText(Path.ChangeExtension(application, ".deps.json"), Deps().ToJsonString());
        string callerOutput = Path.Combine(directory, "public-call.json");
        Environment.SetEnvironmentVariable("RIBBON_V320_REQUEST", request);
        Environment.SetEnvironmentVariable("RIBBON_V320_CALLER_OUTPUT", callerOutput);
        Exception? failure = null;
        int? result = null;
        try { result = WpfCompatibilityHost.Run(application, "RibbonLoaderCallerV320.Entry", "Main"); }
        catch (Exception error) { failure = error; }
        _rows.Add(new { name, request, owner, missing, portableMissing, expectedDefault, result, exception = failure?.GetType().FullName, diagnostic = failure?.ToString(), application, observed = File.Exists(callerOutput) ? JsonNode.Parse(File.ReadAllText(callerOutput)) : null });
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
        Guard.Require(observed.GetProperty("defaultContext").GetBoolean() == expectedDefault && observed.GetProperty("sameApplicationContext").GetBoolean() != expectedDefault, name + ": wrong load context ownership.");
        if (owner is null) return;
        string actualPath = observed.GetProperty("path").GetString()!;
        Guard.Require(actualPath == Path.Combine(directory, owner + ".dll") && observed.GetProperty("mvid").GetGuid().ToString() == Guard.Mvid(Runtime(owner)), name + ": app-local owner path/MVID differs from frozen actual product.");
        Guard.Require(observed.GetProperty("identity").GetString() == AssemblyName.GetAssemblyName(Runtime(owner)).FullName, name + ": owner identity differs.");
        if (owner == "System.Windows.Controls.Ribbon") Guard.Require(observed.GetProperty("value").GetDouble() == 12.5D && observed.GetProperty("absolute").GetBoolean(), name + ": public Ribbon result differs.");
    }
}
