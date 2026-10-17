using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var output = Console.Out;
var errorOutput = Console.Error;
using var capturedOutput = new StringWriter();
using var capturedError = new StringWriter();
ActorContext? context = null;
Assembly? actorAssembly = null, callerAssembly = null;
string? actor = null, caller = null, origin = null, type = null;
string method = "Run";
string? callerHashBefore = null, callerHashAfter = null;
object? result = null, failure = null;
string? returnType = null;
var status = "failed";
try
{
    var options = new Dictionary<string, string>(StringComparer.Ordinal);
    for (var i = 0; i < args.Length; i += 2)
    {
        if (i + 1 == args.Length || args[i] is not ("--actor" or "--caller" or "--type" or "--method" or "--origin") || !options.TryAdd(args[i], args[i + 1]))
            throw new ArgumentException("Usage: --actor DLL --caller DLL --type TYPE [--method Run] --origin product|genuine");
    }
    actor = Path.GetFullPath(options["--actor"]);
    caller = Path.GetFullPath(options["--caller"]);
    type = options["--type"];
    origin = options["--origin"];
    method = options.GetValueOrDefault("--method", "Run");
    if (origin is not ("product" or "genuine")) throw new ArgumentException("Origin must be product or genuine.", "--origin");
    callerHashBefore = Hash(caller);
    Console.SetOut(capturedOutput);
    Console.SetError(capturedError);
    context = new ActorContext(Path.GetDirectoryName(actor)!);
    actorAssembly = context.LoadFromAssemblyPath(actor);
    callerAssembly = context.LoadFromAssemblyPath(caller);
    using var scope = context.EnterContextualReflection();
    var entry = callerAssembly.GetType(type, throwOnError: true)!;
    var run = entry.GetMethod(method, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null)
        ?? throw new MissingMethodException(type, method);
    var value = run.Invoke(null, null);
    returnType = value?.GetType().AssemblyQualifiedName ?? run.ReturnType.AssemblyQualifiedName;
    result = JsonSerializer.SerializeToElement(value, value?.GetType() ?? typeof(object));
    callerHashAfter = Hash(caller);
    if (callerHashBefore != callerHashAfter) throw new InvalidOperationException("Caller DLL changed during execution.");
    if (origin == "genuine" && context.Assemblies.Any(a => a.GetName().Name!.StartsWith("RPF.", StringComparison.Ordinal)))
        throw new InvalidOperationException("Genuine actor closure contains an RPF assembly.");
    status = "succeeded";
}
catch (Exception exception)
{
    failure = Diagnostic(exception);
    Environment.ExitCode = 1;
}
finally
{
    Console.SetOut(output);
    Console.SetError(errorOutput);
    if (callerHashBefore is not null && callerHashAfter is null)
    {
        try { callerHashAfter = Hash(caller!); }
        catch { /* Preserve the original invocation failure if the file disappeared. */ }
    }
}
output.WriteLine(JsonSerializer.Serialize(new
{
    status, exitCode = Environment.ExitCode, origin, type, method,
    actorPath = actor, callerPath = caller,
    actor = actorAssembly is null ? null : Identity(actorAssembly),
    caller = callerAssembly is null ? null : Identity(callerAssembly),
    callerHashBefore, callerHashAfter,
    callerUnchanged = callerHashBefore is not null && callerHashBefore == callerHashAfter,
    result, returnType, error = failure,
    stdout = capturedOutput.ToString(), stderr = capturedError.ToString(),
    bindings = context?.Assemblies.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(Identity).ToArray(),
    resolutions = context?.Resolutions,
}));

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static object Identity(Assembly assembly) => new
{
    name = assembly.FullName, path = assembly.Location,
    sha256 = string.IsNullOrEmpty(assembly.Location) ? null : Hash(assembly.Location),
    mvid = assembly.ManifestModule.ModuleVersionId,
    context = AssemblyLoadContext.GetLoadContext(assembly)?.Name,
};
static object Diagnostic(Exception exception) => new
{
    type = exception.GetType().AssemblyQualifiedName, message = exception.Message,
    hresult = exception.HResult, hresultHex = $"0x{exception.HResult:X8}",
    parameter = (exception as ArgumentException)?.ParamName,
    fullError = exception.ToString(), stack = exception.StackTrace,
    inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
    innerExceptions = exception is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null,
    loaderExceptions = exception is ReflectionTypeLoadException load
        ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
};

sealed class ActorContext(string directory) : AssemblyLoadContext("CollectionActorV796", isCollectible: true)
{
    private readonly HashSet<string> platformNames = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "")
        .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
        .Where(path => string.Equals(Path.GetDirectoryName(path), Path.GetDirectoryName(typeof(object).Assembly.Location), StringComparison.OrdinalIgnoreCase))
        .Select(path => Path.GetFileNameWithoutExtension(path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    public List<object> Resolutions { get; } = [];
    protected override Assembly? Load(AssemblyName name)
    {
        var candidate = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(candidate))
        {
            var assembly = LoadFromAssemblyPath(candidate);
            if (assembly.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
                throw new BadImageFormatException("Reference assemblies cannot serve as runtime actors.", candidate);
            Resolutions.Add(new { requested = name.FullName, source = "actor-private", path = candidate, resolved = assembly.FullName });
            return assembly;
        }
        if (name.Name is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml" ||
            name.Name!.StartsWith("RPF.", StringComparison.Ordinal) || !platformNames.Contains(name.Name))
        {
            Resolutions.Add(new { requested = name.FullName, source = "forbidden-fallback", path = candidate });
            throw new FileNotFoundException("Required actor-private dependency is absent; default-context fallback is forbidden.", candidate);
        }
        Resolutions.Add(new { requested = name.FullName, source = "shared-runtime" });
        return null;
    }
}
