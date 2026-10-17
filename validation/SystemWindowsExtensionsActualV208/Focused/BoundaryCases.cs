using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using RPF.System.Xaml.Build;
using RPF.Wpf.Compatibility;

[NotInParallel]
public sealed class BoundaryCases
{
    private readonly List<object> _rows = new();
    private string _fixture = "";
    private string _work = "";
    private int _sequence;

    [Test]
    public void ActualPublicHostAndMsBuildOwnerPolicy() => RunActualPublicHostAndMsBuildOwnerPolicy();

    private void RunActualPublicHostAndMsBuildOwnerPolicy()
    {
        string manifestPath = Environment.GetEnvironmentVariable("EXTENSIONS_V208_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("EXTENSIONS_V208_OUTPUT") ?? throw new InvalidOperationException("External observation path required.");
        string manifestHash = Guard.Hash(manifestPath);
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
        _fixture = root.GetProperty("fixture").GetString()!;
        _work = output + ".working";
        Guard.Require(!Directory.Exists(_work), "Fresh external working directory required.");
        Directory.CreateDirectory(_work);
        void Audit()
        {
            Guard.Require(Guard.Hash(manifestPath) == manifestHash, "Launcher manifest changed.");
            Guard.Fixture(_fixture);
            Guard.Require(Guard.Hash(Path.Combine(_fixture, "manifest.json")) == root.GetProperty("fixtureManifestSha256").GetString(), "Fixture manifest changed.");
            foreach (var row in root.GetProperty("sourceFiles").EnumerateObject()) Guard.Require(Guard.Hash(row.Name) == row.Value.GetString(), "Harness source changed in flight: " + row.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                Guard.Require(Guard.Hash(binding.GetProperty("source").GetString()!) == binding.GetProperty("sha256").GetString(), "Actual actor source changed during collection.");
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                string runtime = binding.GetProperty("runtime").GetString()!;
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic && Path.GetFileName(assembly.Location) == Path.GetFileName(runtime)).ToArray();
                Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Actual actor path/MVID mismatch: " + runtime);
            }
        }
        // Force both actual public actors to load before in-flight identity checks.
        _ = typeof(WpfCompatibilityHost).Assembly;
        _ = typeof(ValidateExtensionsOwner).Assembly;
        Audit();
        try
        {
            LoaderCases();
            TaskCases();
        }
        finally
        {
            try { Audit(); }
            finally
            {
                Guard.Save(output, new { scope = "Source-guided public actual-product behavior; fixture dependency graphs are test inputs, not package acceptance or genuine-owner oracle receipts.", rows = _rows });
                Guard.Save(output + ".audit.json", new
                {
                    manifestSha256 = manifestHash,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic).Select(assembly => new { path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, context = AssemblyLoadContext.GetLoadContext(assembly)?.Name }),
                    scope = "In-flight actor input SHA and loaded runtime path/MVID; launcher checks original runtime bytes before and after coverage instrumentation.",
                });
            }
        }
    }

    private string NewDirectory(string name)
    {
        string directory = Path.Combine(_work, (++_sequence).ToString("D3") + "-" + name);
        Directory.CreateDirectory(directory);
        return directory;
    }

    private string Genuine(string framework) => Path.Combine(_fixture, "genuine", framework, "System.Windows.Extensions.dll");

    private static string RuntimeTarget(string framework) => ".NETCoreApp,Version=v" + framework[3..];

    // Match the public SDK-generated deps library shape. Missing sha512 on a
    // reference row can abort hostpolicy before the product policy is called.
    private static JsonObject DepsLibrary(string type, string? path = null)
    {
        var metadata = new JsonObject { ["type"] = type, ["serviceable"] = false, ["sha512"] = "" };
        if (path is not null) metadata["path"] = path;
        return metadata;
    }

    private static void RepointDepsApplication(JsonObject deps, string owner)
    {
        var parts = owner.Split('/');
        DepsTarget(deps)["ExtensionsBoundaryCallerV208/1.0.0"]!["dependencies"] = new JsonObject { [parts[0]] = parts[1] };
    }

    private static JsonObject Deps(string framework, string owner = "RPF.System.Xaml/0.1.0", string type = "package", string? asset = null, string kind = "runtime")
    {
        string target = RuntimeTarget(framework);
        return new JsonObject
        {
            ["runtimeTarget"] = new JsonObject { ["name"] = target, ["signature"] = "" },
            ["compilationOptions"] = new JsonObject(),
            ["targets"] = new JsonObject
            {
                [target] = new JsonObject
                {
                    ["ExtensionsBoundaryCallerV208/1.0.0"] = new JsonObject
                    {
                        ["dependencies"] = new JsonObject { [owner.Split('/')[0]] = owner.Split('/')[1] },
                        ["runtime"] = new JsonObject { ["ExtensionsBoundaryCallerV208.dll"] = new JsonObject() },
                    },
                    [owner] = new JsonObject { [kind] = new JsonObject { [asset ?? "lib/" + framework + "/System.Windows.Extensions.dll"] = new JsonObject() } },
                },
            },
            ["libraries"] = new JsonObject
            {
                ["ExtensionsBoundaryCallerV208/1.0.0"] = new JsonObject { ["type"] = "project", ["serviceable"] = false, ["sha512"] = "" },
                [owner] = new JsonObject { ["type"] = type, ["serviceable"] = false, ["sha512"] = "", ["path"] = "rpf.system.xaml/0.1.0" },
            },
        };
    }

    private static JsonObject DepsTarget(JsonObject deps) => (JsonObject)deps["targets"]![deps["runtimeTarget"]!["name"]!.GetValue<string>()]!;

    private void Loader(string name, string framework = "net8.0", Action<JsonObject>? mutate = null, string request = "System.Windows.Extensions", string? expectedException = null, string? expectedMessage = null, string mode = "extensions", string? ownerFile = null, bool omitOwner = false, bool omitDeps = false, int expectedReturn = 17, bool deferDepsMutation = false, Action<string, JsonObject>? prepare = null)
    {
        string directory = NewDirectory("loader-" + name);
        string application = Path.Combine(directory, "ExtensionsBoundaryCallerV208.dll");
        File.Copy(Path.Combine(_fixture, "callers", Path.GetFileName(application)), application);
        string owner = Path.Combine(directory, "System.Windows.Extensions.dll");
        if (!omitOwner) File.Copy(ownerFile ?? Genuine(framework), owner);
        var deps = Deps(framework);
        mutate?.Invoke(deps);
        prepare?.Invoke(directory, deps);
        string depsFile = Path.ChangeExtension(application, ".deps.json");
        string? replacement = deferDepsMutation ? Path.Combine(directory, "changed-policy-deps.json") : null;
        if (replacement is not null) File.WriteAllText(replacement, deps.ToJsonString());
        if (!omitDeps) File.WriteAllText(depsFile, (deferDepsMutation ? Deps(framework) : deps).ToJsonString());
        Environment.SetEnvironmentVariable("EXTENSIONS_V208_MODE", mode);
        Environment.SetEnvironmentVariable("EXTENSIONS_V208_REQUEST", request);
        Environment.SetEnvironmentVariable("EXTENSIONS_V208_DEPS_REPLACEMENT", replacement);
        string callerOutput = Path.Combine(directory, "public-call.json");
        Environment.SetEnvironmentVariable("EXTENSIONS_V208_CALLER_OUTPUT", callerOutput);
        string? exception = null, message = null;
        int? result = null;
        try { result = WpfCompatibilityHost.Run(application, "ExtensionsBoundaryCallerV208.Entry", "Main"); }
        catch (Exception error) { exception = error.GetType().Name; message = error.ToString(); }
        _rows.Add(new { boundary = "public WpfCompatibilityHost.Run", name, application, framework, request, expectedException, exception, message, result, expectedReturn, callerOutput = File.Exists(callerOutput) ? JsonNode.Parse(File.ReadAllText(callerOutput)) : null });
        Guard.Require(exception == expectedException, name + ": expected " + (expectedException ?? "return") + ", got " + exception + " " + message);
        if (expectedMessage is not null) Guard.Require(message?.Contains(expectedMessage, StringComparison.Ordinal) == true, name + ": missing expected diagnostic " + expectedMessage);
        if (expectedException is null)
        {
            Guard.Require(result == expectedReturn, name + ": wrong public return.");
            if (mode == "extensions")
            {
                using var observed = JsonDocument.Parse(File.ReadAllText(callerOutput));
                var value = observed.RootElement;
                Guard.Require(value.GetProperty("sameApplicationContext").GetBoolean() && !value.GetProperty("defaultContext").GetBoolean(), "Extensions must be owned by its actual application ALC.");
                Guard.Require(value.GetProperty("path").GetString() == owner && value.GetProperty("mvid").GetGuid().ToString() == Guard.Mvid(owner), "Loaded genuine full owner path/MVID differs.");
                Guard.Require(Guard.Hash(owner) == Guard.Hash(Genuine(framework)), "Public call changed owner bytes.");
            }
        }
    }

    private void LoaderCases()
    {
        // Default retains its genuine generic owner while the application must
        // select the distinct full Windows asset in its own context.
        string defaultDirectory = NewDirectory("default-genuine-generic-owner");
        string defaultPath = Path.Combine(defaultDirectory, "System.Windows.Extensions.dll");
        File.Copy(Path.Combine(_fixture, "generic", "System.Windows.Extensions.dll"), defaultPath);
        var defaultOwner = AssemblyLoadContext.Default.LoadFromAssemblyPath(defaultPath);
        _rows.Add(new { boundary = "public Default-context preload", path = defaultOwner.Location, identity = defaultOwner.FullName, mvid = defaultOwner.ManifestModule.ModuleVersionId, sha256 = Guard.Hash(defaultOwner.Location) });
        foreach (string framework in new[] { "net8.0", "net9.0", "net10.0", "net11.0" }) Loader("package-" + framework, framework);
        Loader("package-owner-case-insensitive", mutate: deps =>
        {
            const string original = "RPF.System.Xaml/0.1.0", alternate = "rpf.SYSTEM.xaml/0.1.0";
            DepsTarget(deps)[alternate] = DepsTarget(deps)[original]!.DeepClone();
            DepsTarget(deps).Remove(original);
            deps["libraries"]![alternate] = deps["libraries"]![original]!.DeepClone();
            ((JsonObject)deps["libraries"]!).Remove(original);
            RepointDepsApplication(deps, alternate);
        });
        Loader("rid-application-target", mutate: deps =>
        {
            string original = deps["runtimeTarget"]!["name"]!.GetValue<string>();
            string selected = original + "/linux-x64";
            deps["targets"]![selected] = deps["targets"]![original]!.DeepClone();
            ((JsonObject)deps["targets"]!).Remove(original);
            deps["runtimeTarget"]!["name"] = selected;
        });
        Loader("source-reference", mutate: deps =>
        {
            const string source = "System.Windows.Extensions/10.0.0.0";
            DepsTarget(deps).Remove("RPF.System.Xaml/0.1.0");
            DepsTarget(deps)[source] = new JsonObject { ["runtime"] = new JsonObject
            {
                ["System.Windows.Extensions.dll"] = new JsonObject
                {
                    ["assemblyVersion"] = AssemblyName.GetAssemblyName(Genuine("net8.0")).Version!.ToString(),
                    ["fileVersion"] = System.Diagnostics.FileVersionInfo.GetVersionInfo(Genuine("net8.0")).FileVersion,
                },
                ["unrelated.dll"] = new JsonObject(),
            } };
            ((JsonObject)deps["libraries"]!).Remove("RPF.System.Xaml/0.1.0");
            deps["libraries"]![source] = DepsLibrary("reference");
            RepointDepsApplication(deps, source);
        });
        Loader("full-request", request: "System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51");
        Loader("empty-token-request", request: "System.Windows.Extensions, Culture=neutral, PublicKeyToken=null");
        foreach (string request in new[] { "system.windows.extensions", "SYSTEM.WINDOWS.EXTENSIONS" })
        {
            string label = request[0] == 's' ? "lowercase" : "uppercase";
            Loader(label + "-approved-owner", request: request);
            Loader(label + "-generic-owner-rejected", request: request, ownerFile: Path.Combine(_fixture, "generic", "System.Windows.Extensions.dll"), expectedException: "FileLoadException", expectedMessage: "unapproved");
            Loader(label + "-wrong-target-hash-rejected", request: request, ownerFile: Genuine("net9.0"), expectedException: "FileLoadException", expectedMessage: "unapproved");
        }
        Loader("version-mismatch", request: "System.Windows.Extensions, Version=9.0.0.0", expectedException: "FileLoadException", expectedMessage: "incompatible identity");
        Loader("culture-mismatch", request: "System.Windows.Extensions, Culture=fr", expectedException: "FileLoadException", expectedMessage: "incompatible identity");
        Loader("token-mismatch", request: "System.Windows.Extensions, PublicKeyToken=0123456789abcdef", expectedException: "FileLoadException", expectedMessage: "incompatible identity");
        Loader("physical-identity-mismatch", ownerFile: Path.Combine(_fixture, "callers", "ExtensionsBoundaryCallerV208.dll"), expectedException: "FileLoadException", expectedMessage: "incompatible identity");
        Loader("generic-full-owner", ownerFile: Path.Combine(_fixture, "generic", "System.Windows.Extensions.dll"), expectedException: "FileLoadException", expectedMessage: "unapproved");
        Loader("genuine-wrong-target-asset", ownerFile: Genuine("net9.0"), expectedException: "FileLoadException", expectedMessage: "unapproved");
        Loader("missing-owner", omitOwner: true, expectedException: "FileNotFoundException", expectedMessage: "runtime dependency is missing");
        Loader("missing-deps", omitDeps: true, expectedException: "FileNotFoundException");
        Loader("unknown-framework", mutate: deps => deps["runtimeTarget"]!["name"] = ".NETCoreApp,Version=v12.0", expectedException: "FileLoadException", expectedMessage: "unreviewed");
        Loader("missing-target-name-after-resolver", mutate: deps => deps["runtimeTarget"]!["name"] = null, expectedException: "FileLoadException", expectedMessage: "runtime target is missing", deferDepsMutation: true);
        Loader("no-owner", mutate: deps => DepsTarget(deps).Remove("RPF.System.Xaml/0.1.0"), expectedException: "FileLoadException", expectedMessage: "owners=0");
        Loader("two-approved-owners", mutate: deps =>
        {
            DepsTarget(deps)["RPF.System.Xaml/0.2.0"] = DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!.DeepClone();
            deps["libraries"]!["RPF.System.Xaml/0.2.0"] = DepsLibrary("package", "rpf.system.xaml/0.2.0");
        }, expectedException: "FileLoadException", expectedMessage: "owners=2");
        Loader("wrong-package-type", mutate: deps => deps["libraries"]!["RPF.System.Xaml/0.1.0"]!["type"] = "reference", expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("wrong-package-asset", mutate: deps => DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!["runtime"] = new JsonObject { ["lib/net9.0/System.Windows.Extensions.dll"] = new JsonObject() }, expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("uppercase-asset-is-competing", mutate: deps => DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!["runtime"] = new JsonObject { ["lib/net8.0/SYSTEM.WINDOWS.EXTENSIONS.DLL"] = new JsonObject() }, expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("official-package-is-not-source", mutate: deps =>
        {
            DepsTarget(deps).Remove("RPF.System.Xaml/0.1.0");
            DepsTarget(deps)["System.Windows.Extensions/10.0.13"] = new JsonObject { ["runtime"] = new JsonObject { ["System.Windows.Extensions.dll"] = new JsonObject() } };
            ((JsonObject)deps["libraries"]!).Remove("RPF.System.Xaml/0.1.0");
            deps["libraries"]!["System.Windows.Extensions/10.0.13"] = DepsLibrary("package", "system.windows.extensions/10.0.13");
            RepointDepsApplication(deps, "System.Windows.Extensions/10.0.13");
        }, expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("reference-wrong-asset", mutate: deps =>
        {
            DepsTarget(deps).Remove("RPF.System.Xaml/0.1.0");
            DepsTarget(deps)["System.Windows.Extensions/10.0.0.0"] = new JsonObject { ["runtime"] = new JsonObject { ["lib/net8.0/System.Windows.Extensions.dll"] = new JsonObject() } };
            ((JsonObject)deps["libraries"]!).Remove("RPF.System.Xaml/0.1.0");
            deps["libraries"]!["System.Windows.Extensions/10.0.0.0"] = DepsLibrary("reference");
            RepointDepsApplication(deps, "System.Windows.Extensions/10.0.0.0");
        }, expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("runtime-targets-collision", mutate: deps =>
        {
            DepsTarget(deps)["Another.Provider/1.0.0"] = new JsonObject { ["runtimeTargets"] = new JsonObject { ["runtimes/win/lib/net8.0/System.Windows.Extensions.dll"] = new JsonObject { ["rid"] = "win-x64", ["assetType"] = "runtime" } } };
            deps["libraries"]!["Another.Provider/1.0.0"] = DepsLibrary("package", "another.provider/1.0.0");
        }, expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("approved-owner-runtime-targets-rejected", mutate: deps =>
        {
            var owner = (JsonObject)DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!;
            owner["runtimeTargets"] = new JsonObject
            {
                ["lib/net8.0/System.Windows.Extensions.dll"] = new JsonObject { ["rid"] = "linux-x64", ["assetType"] = "runtime" },
            };
            owner.Remove("runtime");
        }, expectedException: "FileLoadException", expectedMessage: "competing");
        Loader("unrelated-runtime-rows", mutate: deps =>
        {
            DepsTarget(deps)["Unrelated/1.0.0"] = new JsonObject { ["runtime"] = new JsonObject { ["unrelated.dll"] = new JsonObject() }, ["runtimeTargets"] = new JsonObject { ["runtimes/win/unrelated.dll"] = new JsonObject { ["rid"] = "win-x64", ["assetType"] = "runtime" } } };
            deps["libraries"]!["Unrelated/1.0.0"] = DepsLibrary("package", "unrelated/1.0.0");
        });
        Loader("ordinary-framework-fallback", request: "System.Collections", mode: "assembly", expectedReturn: 19);
        Loader("reactive-default-forward", request: "ReactiveUI.Primitives.V208.Missing", mode: "assembly", expectedException: "FileNotFoundException");
        foreach (string name in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "RPF.V208.Missing" })
            Loader("portable-missing-" + name, request: name, mode: "assembly", omitOwner: true, expectedException: "FileNotFoundException");
        Loader("native-default-fallback", mode: "native-fallback", expectedException: "DllNotFoundException");
        Loader("native-resolved", mode: "native-resolved", expectedReturn: 23, prepare: (directory, deps) =>
        {
            string nativeDirectory = Path.Combine(directory, "native");
            Directory.CreateDirectory(nativeDirectory);
            File.Copy("/lib/x86_64-linux-gnu/libc.so.6", Path.Combine(nativeDirectory, "libv208native.so"));
            // The genuine system libc remains unchanged. Only the independent
            // caller's private native asset filename is selected by its deps.
            DepsTarget(deps)["ExtensionsBoundaryCallerV208/1.0.0"]!["runtimeTargets"] = new JsonObject
            {
                ["native/libv208native.so"] = new JsonObject { ["rid"] = "linux-x64", ["assetType"] = "native" },
            };
        });

        // Negative SHA fixture appends one byte only to a temporary copy. It is
        // explicitly not an oracle or an altered input to a positive assertion.
        string changedDirectory = NewDirectory("negative-sha-control-only");
        string changed = Path.Combine(changedDirectory, "System.Windows.Extensions.dll");
        File.Copy(Genuine("net8.0"), changed);
        using (var stream = new FileStream(changed, FileMode.Append)) stream.WriteByte(0);
        Loader("changed-temporary-copy-sha-control", ownerFile: changed, expectedException: "FileLoadException", expectedMessage: "unapproved");
    }

    private sealed class Engine : IBuildEngine
    {
        public List<BuildErrorEventArgs> Errors { get; } = new();
        public bool ContinueOnError => false;
        public int LineNumberOfTaskNode => 0;
        public int ColumnNumberOfTaskNode => 0;
        public string ProjectFileOfTaskNode => "V208-independent-public-task-fixture.proj";
        public void LogErrorEvent(BuildErrorEventArgs value) => Errors.Add(value);
        public void LogWarningEvent(BuildWarningEventArgs value) { }
        public void LogMessageEvent(BuildMessageEventArgs value) { }
        public void LogCustomEvent(CustomBuildEventArgs value) { }
        public bool BuildProjectFile(string projectFileName, string[] targetNames, System.Collections.IDictionary globalProperties, System.Collections.IDictionary targetOutputs) => throw new NotSupportedException();
    }

    private static JsonObject Assets(string directory, string framework)
    {
        string asset = "lib/" + framework + "/System.Windows.Extensions.dll";
        return new JsonObject
        {
            ["targets"] = new JsonObject
            {
                [framework] = new JsonObject
                {
                    ["RPF.System.Xaml/0.1.0"] = new JsonObject
                    {
                        ["compile"] = new JsonObject { [asset] = new JsonObject() },
                        ["runtime"] = new JsonObject { [asset] = new JsonObject() },
                    },
                },
            },
            ["libraries"] = new JsonObject { ["RPF.System.Xaml/0.1.0"] = new JsonObject { ["type"] = "package", ["path"] = "rpf.system.xaml/0.1.0" } },
            ["packageFolders"] = new JsonObject { [Path.Combine(directory, "absent-packages") + "/"] = new JsonObject(), [Path.Combine(directory, "packages") + "/"] = new JsonObject() },
            ["project"] = new JsonObject { ["frameworks"] = new JsonObject { [framework] = new JsonObject { ["targetAlias"] = framework } } },
        };
    }

    private static JsonObject AssetTarget(JsonObject root, string framework = "net8.0") => (JsonObject)root["targets"]![framework]!;
    private static JsonObject AssetOwner(JsonObject root) => (JsonObject)AssetTarget(root)["RPF.System.Xaml/0.1.0"]!;

    private void TaskCase(string name, string framework = "net8.0", string phase = "Assets", bool success = true, string? message = null, Action<JsonObject, ValidateExtensionsOwner, string>? mutate = null, Action<JsonObject>? mutateDeps = null)
    {
        string directory = NewDirectory("task-" + name);
        string physical = Path.Combine(directory, "packages", "rpf.system.xaml", "0.1.0", "lib", framework, "System.Windows.Extensions.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(physical)!);
        File.Copy(Genuine(framework), physical);
        var root = Assets(directory, framework);
        var deps = Deps(framework);
        mutateDeps?.Invoke(deps);
        string depsFile = Path.Combine(directory, "consumer.deps.json");
        File.WriteAllText(depsFile, deps.ToJsonString());
        var engine = new Engine();
        var task = new ValidateExtensionsOwner
        {
            BuildEngine = engine,
            AssetsFile = Path.Combine(directory, "project.assets.json"),
            TargetFramework = framework,
            NuGetTargetMoniker = RuntimeTarget(framework),
            Phase = phase,
            DepsFile = depsFile,
            Files = new ITaskItem[] { new TaskItem(physical, new Dictionary<string, string> { ["RelativePath"] = "System.Windows.Extensions.dll" }) },
        };
        mutate?.Invoke(root, task, physical);
        File.WriteAllText(task.AssetsFile, root.ToJsonString());
        bool result = task.Execute();
        _rows.Add(new { boundary = "actual public MSBuild ValidateExtensionsOwner.Execute", name, framework, phase, success, result, assets = task.AssetsFile, deps = depsFile, errors = engine.Errors.Select(error => new { error.Code, error.Message, error.File }) });
        Guard.Require(result == success, name + ": unexpected task result: " + string.Join("; ", engine.Errors.Select(error => error.Message)));
        Guard.Require(success ? engine.Errors.Count == 0 : engine.Errors.Count == 1 && engine.Errors[0].Code == "RPF0011", name + ": public MSBuild diagnostic contract differs.");
        if (message is not null) Guard.Require(engine.Errors[0].Message?.Contains(message, StringComparison.Ordinal) == true, name + ": expected diagnostic fragment missing: " + message);
    }

    private void TaskCases()
    {
        foreach (string framework in new[] { "net8.0", "net9.0", "net10.0", "net11.0" }) TaskCase("approved-" + framework, framework);
        TaskCase("native-backend", success: false, message: "native WindowsWpf", mutate: (_, task, _) => task.Backend = "prefix-WindowsWpf-suffix");
        TaskCase("native-backend-case-insensitive", success: false, message: "native WindowsWpf", mutate: (_, task, _) => task.Backend = "prefix-windowswpf-suffix");
        TaskCase("native-usewpf", success: false, message: "native WindowsWpf", mutate: (_, task, _) => task.UseWpf = "TrUe");
        TaskCase("unreviewed-framework", success: false, message: "Unreviewed", mutate: (_, task, _) => task.TargetFramework = "net12.0");
        TaskCase("rid-target", mutate: (root, task, _) =>
        {
            task.RuntimeIdentifier = "linux-x64";
            root["targets"]!["net8.0/linux-x64"] = root["targets"]!["net8.0"]!.DeepClone();
            ((JsonObject)root["targets"]!).Remove("net8.0");
        });
        TaskCase("normalized-platform-alias", mutate: (root, task, _) =>
        {
            task.TargetFramework = "net8.0-windows";
            task.RuntimeIdentifier = "win-x64";
            root["project"]!["frameworks"] = new JsonObject { ["null-framework"] = null, ["unrelated"] = new JsonObject { ["targetAlias"] = "net9.0" }, ["net8.0-windows7.0"] = new JsonObject { ["targetAlias"] = "net8.0-windows" } };
            root["targets"]!["net8.0-windows7.0/win-x64"] = root["targets"]!["net8.0"]!.DeepClone();
            ((JsonObject)root["targets"]!).Remove("net8.0");
        });
        TaskCase("moniker-fallback", mutate: (root, task, _) =>
        {
            root.Remove("project");
            root["targets"]![task.NuGetTargetMoniker] = root["targets"]!["net8.0"]!.DeepClone();
            ((JsonObject)root["targets"]!).Remove("net8.0");
        });
        TaskCase("normalized-platform-alias-without-rid", mutate: (root, task, _) =>
        {
            task.TargetFramework = "net8.0-windows";
            root["project"]!["frameworks"] = new JsonObject { ["net8.0-windows7.0"] = new JsonObject { ["targetAlias"] = task.TargetFramework } };
            root["targets"]!["net8.0-windows7.0"] = root["targets"]!["net8.0"]!.DeepClone();
            ((JsonObject)root["targets"]!).Remove("net8.0");
        });
        TaskCase("moniker-fallback-with-rid", mutate: (root, task, _) =>
        {
            task.RuntimeIdentifier = "linux-x64";
            root.Remove("project");
            root["targets"]![task.NuGetTargetMoniker + "/" + task.RuntimeIdentifier] = root["targets"]!["net8.0"]!.DeepClone();
            ((JsonObject)root["targets"]!).Remove("net8.0");
        });
        TaskCase("package-owner-case-insensitive", phase: "Deps", mutate: (root, _, _) =>
        {
            const string original = "RPF.System.Xaml/0.1.0", alternate = "rpf.SYSTEM.xaml/0.1.0";
            AssetTarget(root)[alternate] = AssetTarget(root)[original]!.DeepClone();
            AssetTarget(root).Remove(original);
            root["libraries"]![alternate] = root["libraries"]![original]!.DeepClone();
            ((JsonObject)root["libraries"]!).Remove(original);
        }, mutateDeps: deps =>
        {
            const string original = "RPF.System.Xaml/0.1.0", alternate = "rpf.SYSTEM.xaml/0.1.0";
            DepsTarget(deps)[alternate] = DepsTarget(deps)[original]!.DeepClone();
            DepsTarget(deps).Remove(original);
        });
        TaskCase("missing-target", success: false, message: "exact restored target is missing", mutate: (root, _, _) => root["targets"] = new JsonObject());
        TaskCase("missing-targets-group", success: false, message: "exact restored target is missing", mutate: (root, _, _) => root.Remove("targets"));
        TaskCase("missing-target-no-project", success: false, message: "exact restored target is missing", mutate: (root, _, _) => { root.Remove("project"); root["targets"] = new JsonObject(); });
        TaskCase("missing-target-no-frameworks", success: false, message: "exact restored target is missing", mutate: (root, _, _) => { root["project"] = new JsonObject(); root["targets"] = new JsonObject(); });
        TaskCase("empty-compile", success: false, message: "restored compile contract, found 0", mutate: (root, _, _) => AssetOwner(root).Remove("compile"));
        TaskCase("empty-runtime", success: false, message: "restored runtime owner, found 0", mutate: (root, _, _) => AssetOwner(root).Remove("runtime"));
        TaskCase("unrelated-assets", mutate: (root, _, _) =>
        {
            AssetOwner(root)["compile"]!["lib/net8.0/Other.dll"] = new JsonObject();
            AssetOwner(root)["runtime"]!["lib/net8.0/Other.dll"] = new JsonObject();
            AssetTarget(root)["Unrelated/1.0.0"] = new JsonObject();
        });
        TaskCase("missing-library-metadata", success: false, message: "non-package", mutate: (root, _, _) => ((JsonObject)root["libraries"]!).Remove("RPF.System.Xaml/0.1.0"));
        TaskCase("missing-libraries", success: false, message: "non-package", mutate: (root, _, _) => root.Remove("libraries"));
        TaskCase("non-package-metadata", success: false, message: "non-package", mutate: (root, _, _) => root["libraries"]!["RPF.System.Xaml/0.1.0"]!["type"] = "project");
        TaskCase("missing-restored-file", success: false, message: "Missing restored", mutate: (_, _, physical) => File.Delete(physical));
        TaskCase("empty-package-folders", success: false, message: "Missing restored", mutate: (root, _, _) => root["packageFolders"] = new JsonObject());
        TaskCase("wrong-genuine-hash", success: false, message: "Unapproved physical", mutate: (_, _, physical) => File.Copy(Genuine("net9.0"), physical, true));
        TaskCase("generic-full-owner", success: false, message: "Unapproved physical", mutate: (_, _, physical) => File.Copy(Path.Combine(_fixture, "generic", "System.Windows.Extensions.dll"), physical, true));
        TaskCase("independent-caller-wrong-identity", success: false, message: "Unapproved physical", mutate: (_, _, physical) => File.Copy(Path.Combine(_fixture, "callers", "ExtensionsBoundaryCallerV208.dll"), physical, true));
        TaskCase("competing-official-owner", success: false, message: "Competing provider", mutate: (root, _, _) =>
        {
            AssetTarget(root)["System.Windows.Extensions/10.0.13"] = AssetOwner(root).DeepClone();
            root["libraries"]!["System.Windows.Extensions/10.0.13"] = root["libraries"]!["RPF.System.Xaml/0.1.0"]!.DeepClone();
        });
        TaskCase("approved-owner-wrong-asset", success: false, message: "Competing provider", mutate: (root, _, physical) =>
        {
            string wrong = Path.Combine(Path.GetDirectoryName(physical)!, "nested", "System.Windows.Extensions.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(wrong)!);
            File.Copy(physical, wrong);
            AssetOwner(root)["compile"] = new JsonObject { ["lib/net8.0/nested/System.Windows.Extensions.dll"] = new JsonObject() };
        });
        TaskCase("two-approved-restored-owners", success: false, message: "restored compile contract, found 2", mutate: (root, _, _) =>
        {
            AssetTarget(root)["RPF.System.Xaml/0.2.0"] = AssetOwner(root).DeepClone();
            root["libraries"]!["RPF.System.Xaml/0.2.0"] = root["libraries"]!["RPF.System.Xaml/0.1.0"]!.DeepClone();
        });
        TaskCase("runtime-targets-same-restored-path-deduplicated", mutate: (root, _, _) => AssetOwner(root)["runtimeTargets"] = AssetOwner(root)["runtime"]!.DeepClone());
        TaskCase("two-restored-runtime-owners", success: false, message: "restored runtime owner, found 2", mutate: (root, _, _) =>
        {
            AssetTarget(root)["RPF.System.Xaml/0.2.0"] = new JsonObject { ["runtime"] = AssetOwner(root)["runtime"]!.DeepClone() };
            root["libraries"]!["RPF.System.Xaml/0.2.0"] = root["libraries"]!["RPF.System.Xaml/0.1.0"]!.DeepClone();
        });
        TaskCase("references", phase: "References");
        TaskCase("references-deduplicated", phase: "References", mutate: (_, task, physical) => task.Files = new ITaskItem[] { new TaskItem("other.dll"), new TaskItem(physical), new TaskItem(physical) });
        TaskCase("references-missing", phase: "References", success: false, message: "References file, found 0", mutate: (_, task, _) => task.Files = Array.Empty<ITaskItem>());
        TaskCase("references-two-paths", phase: "References", success: false, message: "References file, found 2", mutate: (_, task, physical) =>
        {
            string second = Path.Combine(Path.GetDirectoryName(physical)!, "another", "System.Windows.Extensions.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(second)!); File.Copy(physical, second);
            task.Files = new ITaskItem[] { new TaskItem(physical), new TaskItem(second) };
        });
        TaskCase("references-wrong-hash", phase: "References", success: false, message: "Unapproved physical", mutate: (_, task, physical) =>
        {
            string wrong = Path.Combine(Path.GetDirectoryName(physical)!, "another", "System.Windows.Extensions.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(wrong)!); File.Copy(Genuine("net9.0"), wrong);
            task.Files = new ITaskItem[] { new TaskItem(wrong) };
        });
        TaskCase("publish", phase: "Publish");
        TaskCase("publish-first-unrelated", phase: "Publish", mutate: (_, task, _) => task.Files = new ITaskItem[] { new TaskItem("other.dll"), task.Files[0] });
        TaskCase("publish-wrong-relative", phase: "Publish", success: false, message: "must be app-local", mutate: (_, task, _) => task.Files[0].SetMetadata("RelativePath", "nested\\System.Windows.Extensions.dll"));
        TaskCase("deps", phase: "Deps");
        TaskCase("deps-no-owner", phase: "Deps", success: false, message: "deps runtime owner, found 0", mutateDeps: deps => DepsTarget(deps).Remove("RPF.System.Xaml/0.1.0"));
        TaskCase("deps-two-owners", phase: "Deps", success: false, message: "deps runtime owner, found 2", mutateDeps: deps => DepsTarget(deps)["RPF.System.Xaml/0.2.0"] = DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!.DeepClone());
        TaskCase("deps-official-competing-owner", phase: "Deps", success: false, message: "Deps owner disagrees", mutateDeps: deps => DepsTarget(deps)["System.Windows.Extensions/10.0.13"] = DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!.DeepClone());
        TaskCase("deps-wrong-path", phase: "Deps", success: false, message: "Deps owner disagrees", mutateDeps: deps => DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!["runtime"] = new JsonObject { ["System.Windows.Extensions.dll"] = new JsonObject() });
        TaskCase("deps-uppercase-asset-is-competing", phase: "Deps", success: false, message: "Deps owner disagrees", mutateDeps: deps => DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!["runtime"] = new JsonObject { ["lib/net8.0/SYSTEM.WINDOWS.EXTENSIONS.DLL"] = new JsonObject() });
        TaskCase("deps-runtime-targets", phase: "Deps", success: false, message: "Deps owner disagrees", mutateDeps: deps => DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!["runtimeTargets"] = DepsTarget(deps)["RPF.System.Xaml/0.1.0"]!["runtime"]!.DeepClone());
        TaskCase("deps-unrelated", phase: "Deps", mutateDeps: deps =>
        {
            DepsTarget(deps)["Unrelated/1.0.0"] = new JsonObject { ["runtime"] = new JsonObject { ["Other.dll"] = new JsonObject() }, ["runtimeTargets"] = new JsonObject { ["native/libOther.so"] = new JsonObject { ["rid"] = "linux-x64", ["assetType"] = "native" } } };
        });
        TaskCase("unknown-phase", phase: "Bogus", success: false, message: "Unknown owner-validation phase");
    }
}
