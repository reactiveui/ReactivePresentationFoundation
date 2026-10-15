using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var directory = Path.GetFullPath(args[0]);
var caller = Path.GetFullPath(args[1]);
var before = Hash(caller);
using var context = new ProductContext(directory);
var implementation = context.LoadFromAssemblyPath(Path.Combine(directory, "RPF.WindowsBase.dll"));
var type = implementation.GetType("System.Windows.Threading.Dispatcher", true)!;
var dispatcher = Activator.CreateInstance(type)!;
var pump = type.GetMethod("Pump")!.CreateDelegate<Action>(dispatcher);
int marker = 0;
string? error = null;
try
{
    var fixture = context.LoadFromAssemblyPath(caller);
    marker = (int)fixture.GetType("DispatcherNullableFixture.Calls", true)!.GetMethod("Run")!.Invoke(null, [dispatcher, pump])!;
}
catch (Exception exception)
{
    var actual = exception is TargetInvocationException invocation ? invocation.InnerException! : exception;
    error = actual.GetType().FullName + ": " + actual.Message;
}

Console.WriteLine(JsonSerializer.Serialize(new { marker, error, callerBefore = before, callerAfter = Hash(caller), implementationPath = implementation.Location, implementationSha256 = Hash(implementation.Location), privateContext = !ReferenceEquals(AssemblyLoadContext.GetLoadContext(implementation), AssemblyLoadContext.Default) }));
return marker == 31 && error is null && before == Hash(caller) ? 0 : 2;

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
