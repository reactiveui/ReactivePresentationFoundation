using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

string? actor = null;
string? caller = null;
ActorContext? context = null;
try
{
    if (args.Length < 2 || args.Length > 4)
        throw new ArgumentException("Usage: CallerHost actor.dll caller.dll [Availability|Run] [genuine|product]");
    actor = Path.GetFullPath(args[0]);
    caller = Path.GetFullPath(args[1]);
    var method = args.Length > 2 ? args[2] : "Availability";
    var origin = args.Length > 3 ? args[3] : "genuine";
    if (method is not ("Availability" or "Run") || origin is not ("genuine" or "product"))
        throw new ArgumentException("Unrecognized method or origin.");
    context = new ActorContext(Path.GetDirectoryName(actor)!);
    var product = context.LoadFromAssemblyPath(actor);
    var consumer = context.LoadFromAssemblyPath(caller);
    using var scope = context.EnterContextualReflection();
    var entry = consumer.GetType("RequestCachePolicyConverterReferenceCalls", true)!;
    var availability = (string)entry.GetMethod("Availability")!.Invoke(null, null)!;
    using var rows = JsonDocument.Parse(availability);
    var availabilityEstablished = rows.RootElement.GetArrayLength() > 0 &&
        rows.RootElement.EnumerateArray().All(row => row.GetProperty("error").ValueKind == JsonValueKind.Null);
    // Run retains all case results even when native initialization blocked availability.
    var result = method == "Availability" ? availability : (string)entry.GetMethod("Run")!.Invoke(null, null)!;
    var bindings = context.Assemblies.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(Identity).ToArray();
    var unexpectedProductDependency = origin == "genuine" && context.Assemblies.Any(a => a.GetName().Name!.StartsWith("RPF.", StringComparison.Ordinal));
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        origin, method, actor = Identity(product), caller = Identity(consumer),
        availabilityEstablished = availabilityEstablished && !unexpectedProductDependency,
        unexpectedProductDependency, availability, result, bindings,
    }));
    if (!availabilityEstablished || unexpectedProductDependency)
        Environment.ExitCode = 2;
}
catch (Exception exception)
{
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        actor, caller, availabilityEstablished = false,
        error = Diagnostic(exception),
        bindings = context?.Assemblies.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(Identity).ToArray(),
    }));
    Environment.ExitCode = 1;
}

static object Identity(Assembly assembly) => new
{
    name = assembly.FullName,
    path = assembly.Location,
    sha256 = string.IsNullOrEmpty(assembly.Location) ? null : Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))),
    mvid = assembly.ManifestModule.ModuleVersionId,
};

static object Diagnostic(Exception exception) => new
{
    type = exception.GetType().AssemblyQualifiedName,
    message = exception.Message,
    hresult = exception.HResult,
    parameter = (exception as ArgumentException)?.ParamName,
    stack = exception.StackTrace,
    inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
    loaderExceptions = exception is ReflectionTypeLoadException load
        ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
};

sealed class ActorContext(string directory) : AssemblyLoadContext("RequestCachePolicyConverterReferenceConsumer", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var candidate = string.IsNullOrEmpty(name.CultureName)
            ? Path.Combine(directory, name.Name + ".dll")
            : Path.Combine(directory, name.CultureName, name.Name + ".dll");
        if (File.Exists(candidate))
            return LoadFromAssemblyPath(candidate);
        if (name.Name is "PresentationCore" or "WindowsBase" or "System.Xaml")
            throw new FileNotFoundException("Required actor-directory dependency is absent; default-context fallback is forbidden.", candidate);
        return null;
    }
}
