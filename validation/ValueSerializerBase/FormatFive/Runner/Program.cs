using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var ledgerPath, var ledgerSha, var fixturePath, var caseId, var reportPath])
{
    throw new ArgumentException("EXPECTED_FILES_SHA256 EXPECTED_LEDGER_SHA OWN_FIXTURE FINITE_CASE_ID NEW_REPORT");
}

var scopeMode = "contextual";
if (!CaseIds.All.Contains(caseId, StringComparer.Ordinal)) throw new ArgumentException("Only reviewed finite ValueSerializer helper-format cases are allowed.");
if (AssemblyLoadContext.CurrentContextualReflectionContext is not null) throw new InvalidOperationException("Unexpected inherited reflection context.");

const string OfficialPath = "/dev/shm/rpf-namespace-oracle-feasibility/managed/System.Xaml.dll";
const string OfficialSha = "1c226a7f8139a5f1fd3160de173244e54d881a7bf41227060605ca27214a1908";
const string ManifestPath = "/dev/shm/rpf-namespace-oracle-feasibility/acquisition/managed-manifest.json";
const string PackageSha = "af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2";
const string OfficialIdentity = "System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
if (!OperatingSystem.IsLinux() || RuntimeInformation.FrameworkDescription != ".NET 10.0.12"
    || Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") != "0"
    || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0")
{
    throw new InvalidOperationException("Require Linux .NET10.0.12 and both ReadyToRun switches=0.");
}

if (File.Exists(reportPath) || Hash(ledgerPath) != ledgerSha)
{
    throw new InvalidDataException("Expected-file ledger or new-output guard failed.");
}

var expected = File.ReadAllLines(ledgerPath).Select(line => line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries))
    .ToDictionary(parts => Path.GetFullPath(parts[1].TrimStart('*', ' ')), parts => parts[0], StringComparer.Ordinal);
var runnerPath = Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
fixturePath = Path.GetFullPath(fixturePath);
var runtimePath = Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory());
foreach (var required in new[] { runnerPath, fixturePath, OfficialPath, ManifestPath,
    Path.Combine(runtimePath, "System.Private.CoreLib.dll"), Path.Combine(runtimePath, "libcoreclr.so") })
{
    Verify(required);
}
foreach (var pair in expected)
{
    if (Hash(pair.Key) != pair.Value)
    {
        throw new InvalidDataException("Expected-file preimage changed: " + pair.Key);
    }
}
if (expected[OfficialPath] != OfficialSha || AssemblyName.GetAssemblyName(OfficialPath).FullName != OfficialIdentity)
{
    throw new InvalidDataException("Official System.Xaml identity/hash changed.");
}
using (var acquisition = JsonDocument.Parse(File.ReadAllBytes(ManifestPath)))
{
    var root = acquisition.RootElement;
    var asset = root.GetProperty("Assets").EnumerateArray().Single();
    if (root.GetProperty("PackageId").GetString() != "Microsoft.WindowsDesktop.App.Runtime.win-x64"
        || root.GetProperty("PackageVersion").GetString() != "10.0.13"
        || root.GetProperty("PackageSha256").GetString() != PackageSha
        || asset.GetProperty("Path").GetString() != OfficialPath
        || asset.GetProperty("Sha256").GetString() != OfficialSha
        || asset.GetProperty("Identity").GetString() != OfficialIdentity)
    {
        throw new InvalidDataException("Original verified acquisition selection changed.");
    }
}

var context = new OfficialStaticContext(OfficialPath, OfficialSha, runtimePath, expected);
object? failure = null;
JsonElement? payload = null;
var phase = "official-load";
string? reflectionContextDuring = null;
string? reflectionContextAfter = null;
try
{
    var official = context.LoadFromAssemblyPath(OfficialPath);
    if (official.GetCustomAttributesData().Any(attribute =>
        attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
    {
        throw new InvalidDataException("Never execute a reference assembly.");
    }

    phase = "own-fixture-load";
    var fixture = context.LoadFromAssemblyPath(fixturePath);
    if (fixture.GetReferencedAssemblies().Any(name => name.Name is null || name.Name.StartsWith("RPF.", StringComparison.Ordinal)
        || name.Name is "WindowsBase" or "PresentationCore" or "PresentationFramework"))
    {
        throw new InvalidDataException("Own fixture requests an unapproved desktop/RPF family.");
    }

    var entry = fixture.GetType("ValueSerializerHelperFormatAdmission.Oracle", throwOnError: true)!
        .GetMethod("Run", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        ?? throw new MissingMethodException("Own public oracle entry missing.");
    if (!entry.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(new[] { typeof(string), typeof(string), typeof(string) })
        || entry.ReturnType != typeof(object))
    {
        throw new InvalidDataException("Own public oracle signature changed.");
    }

    phase = "public-value-serializer-helper-format-only";
    if (scopeMode == "contextual")
    {
        using (context.EnterContextualReflection())
        {
            reflectionContextDuring = AssemblyLoadContext.CurrentContextualReflectionContext?.Name;
            payload = InvokeCase(entry);
        }
    }
    else
    {
        reflectionContextDuring = AssemblyLoadContext.CurrentContextualReflectionContext?.Name;
        payload = InvokeCase(entry);
    }
    reflectionContextAfter = AssemblyLoadContext.CurrentContextualReflectionContext?.Name;
    phase = "completed";
}
catch (Exception error)
{
    while (error is TargetInvocationException { InnerException: { } inner }) error = inner;
    failure = Describe(error);
}

// Exception capture inside the reviewed oracle must not turn loader/native failure
// into evidence about converters. The independent runner scans the entire payload.
var blockedInsidePayload = payload.HasValue && ContainsBlocker(payload.Value);
var loaded = AppDomain.CurrentDomain.GetAssemblies().Select(assembly =>
{
    var path = Path.GetFullPath(assembly.Location);
    var owner = AssemblyLoadContext.GetLoadContext(assembly);
    var hash = Hash(path);
    var matches = expected.TryGetValue(path, out var expectedHash) && hash == expectedHash;
    var allowed = matches && (owner == context ? path == OfficialPath || path == fixturePath
        : owner == AssemblyLoadContext.Default && (path == runnerPath
            || Path.GetDirectoryName(path) == runtimePath.TrimEnd(Path.DirectorySeparatorChar)));
    return new { identity = assembly.FullName, path, sha256 = hash, context = owner?.Name,
        isDefault = owner == AssemblyLoadContext.Default, expectedHash, allowed };
}).ToArray();
var officialOwned = loaded.Any(item => item.path == OfficialPath && item.sha256 == OfficialSha && !item.isDefault);
var fixtureOwned = loaded.Any(item => item.path == fixturePath && !item.isDefault);
var unchanged = Hash(ledgerPath) == ledgerSha && expected.All(pair => Hash(pair.Key) == pair.Value);
var correctReflectionScope = reflectionContextAfter is null && (scopeMode == "contextual" ? reflectionContextDuring == context.Name : reflectionContextDuring is null);
var blocked = !correctReflectionScope || failure is not null || context.UnmanagedRequests.Count != 0 || blockedInsidePayload || !officialOwned || !fixtureOwned || !unchanged || loaded.Any(item => !item.allowed);
var report = new
{
    completed = !blocked,
    blocked,
    blockedInsidePayload,
    caseId,
    scopeMode,
    reflectionContextDuring,
    reflectionContextAfter,
    correctReflectionScope,
    phase,
    failure,
    payload,
    officialOwned,
    fixtureOwned,
    unchanged,
    loaded,
    requests = context.Requests,
    unmanagedRequests = context.UnmanagedRequests,
    runtime = RuntimeInformation.FrameworkDescription,
    coreClr = new { path = Path.Combine(runtimePath, "libcoreclr.so"), sha256 = Hash(Path.Combine(runtimePath, "libcoreclr.so")) },
    scope = "Only official System.Xaml10.0.13 public ValueSerializer protected helper observations in same-ALC contextual reflection on Linux.NET10.0.12/R2Roff. No Microsoft bodies/private reflection, DP-specific serialization, native WPF or Windows UI claim.",
};
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath))!);
using (var stream = new FileStream(reportPath, FileMode.CreateNew, FileAccess.Write))
{
    JsonSerializer.Serialize(stream, report, new JsonSerializerOptions { WriteIndented = true });
}
return blocked ? 2 : 0;

JsonElement InvokeCase(MethodInfo entry) => JsonSerializer.SerializeToElement(
    entry.Invoke(null, new object[] { caseId, OfficialPath, OfficialSha }));

void Verify(string path)
{
    if (!expected.TryGetValue(path, out var hash) || Hash(path) != hash)
    {
        throw new InvalidDataException("Required expected path/hash missing: " + path);
    }
}

static bool ContainsBlocker(JsonElement item)
{
    if (item.ValueKind == JsonValueKind.Object)
    {
        foreach (var property in item.EnumerateObject())
        {
            if (property.Name == "guardFailure" && property.Value.ValueKind == JsonValueKind.True) return true;
            if (property.Name == "type" && property.Value.ValueKind == JsonValueKind.String)
            {
                var type = property.Value.GetString()!.Split(',')[0];
                if (type is "System.DllNotFoundException" or "System.EntryPointNotFoundException"
                    or "System.BadImageFormatException" or "System.IO.FileNotFoundException" or "System.IO.FileLoadException"
                    or "System.TypeLoadException" or "System.TypeInitializationException" or "System.Reflection.ReflectionTypeLoadException"
                    or "System.PlatformNotSupportedException" or "System.Runtime.InteropServices.MarshalDirectiveException")
                {
                    return true;
                }
            }
            if (ContainsBlocker(property.Value)) return true;
        }
    }
    else if (item.ValueKind == JsonValueKind.Array)
    {
        foreach (var child in item.EnumerateArray()) if (ContainsBlocker(child)) return true;
    }
    return false;
}

static object Describe(Exception error) => new { type = error.GetType().AssemblyQualifiedName, error.Message,
    parameter = (error as ArgumentException)?.ParamName, inner = error.InnerException is { } inner ? Describe(inner) : null };
static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }

internal sealed class OfficialStaticContext(string officialPath, string officialSha, string runtimePath,
    IReadOnlyDictionary<string, string> expected) : AssemblyLoadContext("official-value-serializer-helper-format-public", isCollectible: false)
{
    public List<string> Requests { get; } = [];
    public List<string> UnmanagedRequests { get; } = [];

    protected override Assembly? Load(AssemblyName name)
    {
        Requests.Add(name.FullName);
        if (name.Name == "System.Xaml")
        {
            Check(officialPath, officialSha);
            return LoadFromAssemblyPath(officialPath);
        }

        var path = Path.Combine(runtimePath, (name.Name ?? throw new InvalidDataException("Unnamed dependency")) + ".dll");
        if (name.Name!.StartsWith("RPF.", StringComparison.Ordinal)
            || name.Name is "WindowsBase" or "PresentationCore" or "PresentationFramework"
            || !expected.TryGetValue(path, out var hash))
        {
            throw new FileNotFoundException("Unreviewed desktop/dependency request: " + name.FullName);
        }
        Check(path, hash);
        var loaded = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        if (loaded.Location != path || AssemblyLoadContext.GetLoadContext(loaded) != AssemblyLoadContext.Default)
        {
            throw new InvalidDataException("BCL owner drift: " + name.FullName);
        }
        return loaded;
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        UnmanagedRequests.Add(unmanagedDllName);
        throw new DllNotFoundException("Oracle blocks any additional native shim/dependency: " + unmanagedDllName);
    }

    private static void Check(string path, string expectedSha)
    {
        using var stream = File.OpenRead(path);
        if (Convert.ToHexStringLower(SHA256.HashData(stream)) != expectedSha)
        {
            throw new InvalidDataException("Selected dependency changed: " + path);
        }
    }
}
