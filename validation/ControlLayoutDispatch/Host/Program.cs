using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is ["metadata", var caller])
{
    using var stream = File.OpenRead(caller);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var members = reader.MemberReferences.Select(handle =>
    {
        var member = reader.GetMemberReference(handle);
        var name = reader.GetString(member.Name);
        var owner = member.Parent.Kind == HandleKind.TypeReference
            ? reader.GetTypeReference((TypeReferenceHandle)member.Parent)
            : default;
        return new
        {
            name,
            owner = member.Parent.Kind == HandleKind.TypeReference
                ? reader.GetString(owner.Namespace) + "." + reader.GetString(owner.Name)
                : member.Parent.Kind.ToString(),
            signatureHex = Convert.ToHexString(reader.GetBlobBytes(member.Signature)),
        };
    }).Where(member => member.name is "MeasureOverride" or "ArrangeOverride" or "MeasureCore" or "ArrangeCore" or "Measure" or "Arrange").ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new { scope = "Own caller MemberRef table only; no framework implementation IL", caller = Path.GetFullPath(caller), sha256 = Hash(caller), members }));
    return 0;
}

if (args.Length is < 4 or > 5 || args[0] != "run")
{
    throw new ArgumentException("metadata caller | run runtime caller method [argument]");
}

var directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[1]));
var context = new PrivateContext(directory);
try
{
    using var scope = context.EnterContextualReflection();
    var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(args[2]));
    var method = assembly.GetType("RefreshAuthorityCalls", true)!.GetMethod(args[3]) ?? throw new MissingMethodException();
    var result = method.Invoke(null, args.Length == 5 ? [args[4]] : null);
    var owners = context.Assemblies.Where(item => item.GetName().Name is "RPF.Core" or "RPF.WindowsBase" or "WindowsBase" or "System.Xaml" or "PresentationCore" or "PresentationFramework").OrderBy(item => item.GetName().Name).Select(item => new
    {
        name = item.GetName().Name,
        path = item.Location,
        sha256 = Hash(item.Location),
        privateContext = ReferenceEquals(AssemblyLoadContext.GetLoadContext(item), context),
        fromRuntime = item.Location.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal),
    }).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        method = args[3],
        result,
        expectedMarker = result is int ? 31 : (int?)null,
        fixtureSha256 = Hash(assembly.Location),
        fixturePrivate = ReferenceEquals(AssemblyLoadContext.GetLoadContext(assembly), context),
        contextualReflection = true,
        owners,
    }));
    return result is int marker && marker != 31 ? 1 : 0;
}
catch (Exception failure)
{
    var actual = failure is TargetInvocationException { InnerException: { } inner } ? inner : failure;
    Console.WriteLine(JsonSerializer.Serialize(new { exception = actual.GetType().FullName, actual.Message }));
    return 2;
}
finally
{
    context.Unload();
}

static string Hash(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}

internal sealed class PrivateContext(string directory) : AssemblyLoadContext("control-layout-admission", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
