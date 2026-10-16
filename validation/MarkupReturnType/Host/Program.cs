using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Supply the frozen runtime directory and caller DLL.");
var runtime = Path.GetFullPath(args[0]);
var caller = Path.GetFullPath(args[1]);
var callerBefore = Hash(caller);
using var context = new ProductContext(runtime);
int marker = 0;
string? error = null;
try
{
    var assembly = context.LoadFromAssemblyPath(caller);
    marker = (int)assembly.GetType("MarkupReturnTypeFixture.Calls", true)!.GetMethod("Run")!.Invoke(null, null)!;
}
catch (Exception exception)
{
    var actual = exception is TargetInvocationException invocation ? invocation.InnerException! : exception;
    error = actual.GetType().FullName + ": " + actual.Message;
}

var implementation = context.Assemblies.SingleOrDefault(assembly => assembly.GetName().Name == "System.Xaml");
Console.WriteLine(JsonSerializer.Serialize(new { marker, error, callerBefore, callerAfter = Hash(caller), implementationPath = implementation?.Location, implementationSha256 = implementation is null ? null : Hash(implementation.Location), privateContext = implementation is not null && !ReferenceEquals(AssemblyLoadContext.GetLoadContext(implementation), AssemblyLoadContext.Default) }));
return marker == 31 && error is null && callerBefore == Hash(caller) ? 0 : 2;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

sealed class ProductContext(string directory) : AssemblyLoadContext(true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    public void Dispose() => Unload();
}
