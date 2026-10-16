using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var manifestPath, var manifestHash, var fixturePath, var fixtureHash, var methodName, var reportPath]) throw new ArgumentException("MANIFEST EXPECTED_MANIFEST_SHA FROZEN_OBSERVER EXPECTED_OBSERVER_SHA CASE NEW_REPORT");
var cases = new[] { "ReplaceDifferent", "ReplaceEqual", "InvalidIndexedWrites", "ThrowOnRemove", "ReentryOnRemove", "SubscriptionsOnRemove", "AddRemoveClear", "EmptyCapabilities" };
if (!cases.Contains(methodName, StringComparer.Ordinal)) throw new ArgumentException("Case not in finite reviewed public-only matrix.");
if (File.Exists(reportPath) || Hash(manifestPath) != manifestHash || Hash(fixturePath) != fixtureHash) throw new InvalidDataException("Preimage/output guard failed.");
if (!OperatingSystem.IsLinux() || RuntimeInformation.FrameworkDescription != ".NET 10.0.12" || Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") != "0" || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0") throw new InvalidOperationException("Reviewed Linux core runtime and IL-only execution switches required.");
using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
var root = manifest.RootElement;
if (root.GetProperty("PackageId").GetString() != "Microsoft.WindowsDesktop.App.Runtime.win-x64" || root.GetProperty("PackageVersion").GetString() != "10.0.13" || root.GetProperty("PackageSha256").GetString() != "af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2" || root.GetProperty("Member").GetString() != "runtimes/win-x64/lib/net10.0/WindowsBase.dll") throw new InvalidDataException("Wrong verified package/member.");
var asset = root.GetProperty("Asset");
var officialPath = Path.GetFullPath(asset.GetProperty("Path").GetString()!);
var officialHash = asset.GetProperty("Sha256").GetString()!;
var officialIdentity = asset.GetProperty("Identity").GetString()!;
if (Hash(officialPath) != officialHash || AssemblyName.GetAssemblyName(officialPath).FullName != officialIdentity || officialIdentity != "WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35") throw new InvalidDataException("Official asset guard failed.");
var context = new OfficialGroupContext(officialPath, officialHash);
object? error = null;
int? marker = null;
var phase = "official-load";
var oldWriter = Console.Out;
using var capture = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
try
{
    var official = context.LoadFromAssemblyPath(officialPath);
    phase = "public-type-check";
    var group = official.GetType("System.ComponentModel.SortDescriptionCollection", true)!;
    if (!group.IsPublic || group.IsAbstract || group.IsSealed) throw new InvalidDataException("Wrong public sorting collection shape.");
    phase = "own-fixture-load";
    var fixture = context.LoadFromAssemblyPath(Path.GetFullPath(fixturePath));
    if (fixture.GetReferencedAssemblies().Any(name => name.Name?.StartsWith("RPF.", StringComparison.Ordinal) == true)) throw new InvalidDataException("Oracle fixture must not reference RPF.");
    var entry = fixture.GetType("SortDescriptionCollectionPolicyObserver", true)!.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly) ?? throw new MissingMethodException();
    if (entry.GetParameters().Length != 0 || entry.ReturnType != typeof(int)) throw new InvalidDataException("Wrong own public observer entry.");
    phase = "public-api-observation";
    Console.SetOut(capture);
    marker = (int?)entry.Invoke(null, null);
    phase = "completed";
}
catch (Exception failure)
{
    while (failure is TargetInvocationException { InnerException: { } inner }) failure = inner;
    error = Describe(failure);
}
finally { Console.SetOut(oldWriter); }
var core = Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory());
var runner = Assembly.GetExecutingAssembly().Location;
var loaded = AppDomain.CurrentDomain.GetAssemblies().Select(assembly =>
{
    var path = assembly.Location;
    var owner = AssemblyLoadContext.GetLoadContext(assembly);
    var name = assembly.GetName().Name!;
    var hash = Hash(path);
    var allowed = owner == context ? path == officialPath && hash == officialHash || path == Path.GetFullPath(fixturePath) && hash == fixtureHash
        : owner == AssemblyLoadContext.Default && !name.StartsWith("RPF.", StringComparison.Ordinal) && name != "WindowsBase" && name != "System.Xaml" && (path == runner || Path.GetFullPath(path).StartsWith(core, StringComparison.Ordinal));
    return new { identity = assembly.FullName, path, sha256 = hash, context = owner?.Name, isDefault = owner == AssemblyLoadContext.Default, allowed };
}).ToArray();
var officialOwner = loaded.Any(item => item.path == officialPath && item.sha256 == officialHash && !item.isDefault);
var unchanged = Hash(officialPath) == officialHash && Hash(fixturePath) == fixtureHash && Hash(manifestPath) == manifestHash;
var passed = error is null && marker == 31 && officialOwner && loaded.All(item => item.allowed) && unchanged;
var report = new { passed, methodName, marker, phase, error, stdout = capture.ToString(), officialOwner, unchanged, loaded, requests = context.Requests, runtime = RuntimeInformation.FrameworkDescription, os = RuntimeInformation.OSDescription,
    scope = "Official WindowsBase 10.0.13 managed public-API observation under Linux .NET10.0.12 with ReadyToRun disabled. Own public observer only; no Microsoft bodies/private reflection, RPF substitute, native WPF or Windows UI certification." };
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath))!);
using (var file = new FileStream(reportPath, FileMode.CreateNew, FileAccess.Write)) JsonSerializer.Serialize(file, report, new JsonSerializerOptions { WriteIndented = true });
return passed ? 0 : 1;
static object Describe(Exception error) => new { type = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName, inner = error.InnerException is null ? null : Describe(error.InnerException) };
static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }

internal sealed class OfficialGroupContext(string officialPath, string officialHash) : AssemblyLoadContext("official-sort-public-api", isCollectible: false)
{
    public List<string> Requests { get; } = [];
    protected override Assembly? Load(AssemblyName name)
    {
        Requests.Add(name.FullName);
        if (name.Name == "WindowsBase")
        {
            using var stream = File.OpenRead(officialPath);
            if (Convert.ToHexStringLower(SHA256.HashData(stream)) != officialHash) throw new InvalidDataException("Official runtime asset changed.");
            return LoadFromAssemblyPath(officialPath);
        }
        var corePath = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), (name.Name ?? throw new InvalidDataException("Unnamed dependency")) + ".dll");
        if (!File.Exists(corePath) || name.Name!.StartsWith("RPF.", StringComparison.Ordinal) || name.Name is "System.Xaml" or "PresentationCore" or "PresentationFramework") throw new FileNotFoundException("Unreviewed desktop/dependency request: " + name.FullName);
        return AssemblyLoadContext.Default.LoadFromAssemblyName(name);
    }
    protected override nint LoadUnmanagedDll(string unmanagedDllName) => throw new DllNotFoundException("Oracle prohibits additional native shims/dependencies: " + unmanagedDllName);
}
