using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length is not (3 or 5)) throw new ArgumentException("runtime caller output");
var runtime = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[0]));
var caller = Path.GetFullPath(args[1]);
var context = new PrivateContext(runtime);
try
{
    using var scope = context.EnterContextualReflection();
    var assembly = context.LoadFromAssemblyPath(caller);
    var result = args.Length == 5
        ? (int)(assembly.GetType(args[3], true)!.GetMethod(args[4]) ?? throw new MissingMethodException()).Invoke(null, null)!
        : (int)(assembly.EntryPoint ?? throw new MissingMethodException()).Invoke(null, [new[] { Path.GetFullPath(args[2]) }])!;
    var owners = context.Assemblies.Where(item => item.GetName().Name is "RPF.Core" or "RPF.WindowsBase" or "WindowsBase" or "System.Xaml" or "PresentationCore" or "PresentationFramework" or "RPF.Wpf.Skia" or "SkiaSharp").OrderBy(item => item.GetName().Name).Select(item => new
    {
        name = item.GetName().Name, path = item.Location, sha256 = Hash(item.Location),
        privateContext = ReferenceEquals(AssemblyLoadContext.GetLoadContext(item), context),
        fromRuntime = item.Location.StartsWith(runtime + Path.DirectorySeparatorChar, StringComparison.Ordinal),
    }).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new { runtimeVersion = Environment.Version.ToString(), corelibPath = typeof(object).Assembly.Location, corelibSha256 = Hash(typeof(object).Assembly.Location), caller, callerSha256 = Hash(caller), fixturePrivate = ReferenceEquals(AssemblyLoadContext.GetLoadContext(assembly), context), owners, native = context.Native, result }));
    return args.Length == 5 ? result == 31 ? 0 : 1 : result;
}
catch (Exception error)
{
    var actual = error is TargetInvocationException { InnerException: { } inner } ? inner : error;
    Console.WriteLine(JsonSerializer.Serialize(new { exception = actual.GetType().FullName, actual.Message, actual.StackTrace }));
    return 2;
}
finally { context.Unload(); }

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

internal sealed class PrivateContext(string directory) : AssemblyLoadContext("control-rendering-before", isCollectible: true)
{
    public List<object> Native { get; } = [];

    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    protected override nint LoadUnmanagedDll(string name)
    {
        var file = name.EndsWith(".so", StringComparison.Ordinal) ? name : name.StartsWith("lib", StringComparison.Ordinal) ? name + ".so" : "lib" + name + ".so";
        var path = Path.Combine(directory, "runtimes", "linux-x64", "native", file);
        if (!File.Exists(path)) return 0;
        Native.Add(new { name, path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) });
        return LoadUnmanagedDllFromPath(path);
    }
}
