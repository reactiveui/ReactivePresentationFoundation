using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length == 2 && args[0] == "--guard-only")
{
    ClosureGuard.Verify(args[1]);
    return;
}
if (args.Length is not (3 or 5) || (args.Length == 5 && args[3] != "--wrong-loaded-path"))
    throw new ArgumentException("<physical-eight-assembly-dir> <sealed-typed-caller.dll> <official-public-oracle.json or -> [--wrong-loaded-path <WindowsBase.dll>]; or --guard-only <dir>");
var context = new CandidateContext(args[0]);
// Negative control: loading identical bytes from another path must fail the actual-load guard.
if (args.Length == 5) context.LoadFromAssemblyPath(Path.GetFullPath(args[4]));
context.VerifyLoaded("before");
var callerPath = Path.GetFullPath(args[1]);
if (AssemblyName.GetAssemblyName(callerPath).Name is not ("LiveShapingReferenceCallerV1855" or "LiveShapingSdkConsumerV1855"))
    throw new InvalidDataException("Wrong genuine-reference or SDK caller assembly.");
var caller = context.LoadFromAssemblyPath(callerPath);
if (AssemblyLoadContext.GetLoadContext(caller) != context || Path.GetFullPath(caller.Location) != callerPath)
    throw new InvalidDataException("Genuine caller escaped its exact isolated path.");
using var reflectionScope = context.EnterContextualReflection();
var rows = RunCaller(context, caller);
context.VerifyLoaded("after");
if (args[2] != "-" && !JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(args[2])), JsonNode.Parse(rows))) throw new InvalidDataException("Official public caller mismatch");
Console.WriteLine(rows);

[MethodImpl(MethodImplOptions.NoInlining)]
static string RunCaller(CandidateContext context, Assembly caller)
{
    var canonical = context.Assemblies.Single(a => a.GetName().Name == "WindowsBase");
    var owner = canonical.GetType("System.ComponentModel.ICollectionViewLiveShaping", true)!.Assembly;
    if (owner != canonical || owner.FullName != "WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")
        throw new InvalidDataException("Wrong actual type owner: " + owner.FullName);
    return (string)caller.GetType("LiveShapingReferenceCallerV1855", true)!.GetMethod("Run")!.Invoke(null, null)!;
}

sealed class CandidateContext : AssemblyLoadContext
{
    private readonly string directory;
    private readonly Dictionary<string, ClosureGuard.Input> candidates;
    private readonly Dictionary<string, string> platform = new(StringComparer.Ordinal);
    // Additional runtime dependencies are pinned separately, never added to the eight-row seal.
    private static readonly Dictionary<string, string> DependencyHashes = new(StringComparer.Ordinal)
    {
        ["ReactiveUI.Disposables"] = "163640059f959096ce0f5d5596210991e14b1f8b981bfe5964d3fdab080a13ab",
        ["ReactiveUI.Primitives.Core"] = "47c1d27f5eb32397d3e67ab8cd818a7865fdea6c5b9c304b1d722c53ee50def2"
    };

    internal CandidateContext(string directory) : base("LiveShaping sealed candidate", false)
    {
        this.directory = Path.GetFullPath(directory);
        candidates = ClosureGuard.Verify(this.directory, false).ToDictionary(i => Path.GetFileNameWithoutExtension(i.file), StringComparer.Ordinal);
        foreach (var pair in DependencyHashes)
        {
            var path = Path.Combine(this.directory, pair.Key + ".dll");
            var identity = AssemblyName.GetAssemblyName(path);
            if (identity.Name != pair.Key) throw new InvalidDataException("Wrong runtime dependency: " + path);
            CheckHash(path, pair.Value);
            candidates.Add(pair.Key, new(path, pair.Value, identity.FullName!));
        }
        var runtime = Path.TrimEndingDirectorySeparator(Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory()));
        foreach (var path in ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var full = Path.GetFullPath(path);
            var name = Path.GetFileNameWithoutExtension(full);
            if (Path.GetDirectoryName(full) == runtime && !candidates.ContainsKey(name) &&
                name is not ("WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Xaml") && !name.StartsWith("RPF.", StringComparison.Ordinal))
                platform.TryAdd(name, full);
        }
    }

    protected override Assembly? Load(AssemblyName name)
    {
        if (name.Name is not null && candidates.ContainsKey(name.Name)) return LoadCandidate(name.Name);
        if (name.Name is not null && platform.TryGetValue(name.Name, out var path))
        {
            var assembly = Default.LoadFromAssemblyPath(path);
            if (Path.GetFullPath(assembly.Location) != path) throw new FileLoadException("Wrong BCL load path: " + assembly.Location);
            return assembly;
        }
        throw new FileNotFoundException("Dependency outside sealed candidate and runtime BCL; fallback forbidden.", name.FullName);
    }

    private Assembly LoadCandidate(string name)
    {
        var input = candidates[name];
        CheckHash(input.file, input.sha256);
        var assembly = Assemblies.SingleOrDefault(a => a.GetName().Name == name) ?? LoadFromAssemblyPath(input.file);
        if (GetLoadContext(assembly) != this || Path.GetFullPath(assembly.Location) != input.file || assembly.FullName != input.identity)
            throw new InvalidDataException("Wrong actual loaded candidate identity or path: " + assembly.FullName + " at " + assembly.Location);
        CheckHash(assembly.Location, input.sha256);
        return assembly;
    }

    internal void VerifyLoaded(string phase)
    {
        ClosureGuard.Verify(directory, false);
        var inputs = candidates.Keys.Select(name =>
        {
            var assembly = LoadCandidate(name);
            return new { name, identity = assembly.FullName, path = assembly.Location, sha256 = candidates[name].sha256 };
        }).ToArray();
        // Keep stdout as the existing public-call JSON; diagnostic receipts go to stderr.
        Console.Error.WriteLine(JsonSerializer.Serialize(new { phase, passed = true, sealedCount = ClosureGuard.Names.Length, inputs }));
    }

    private static void CheckHash(string path, string expected)
    {
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != expected)
            throw new InvalidDataException("Runtime dependency/candidate hash mismatch: " + path);
    }
}
