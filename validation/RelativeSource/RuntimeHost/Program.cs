using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var products = Path.GetFullPath(args[0]);
var fixture = Path.GetFullPath(args[1]);
var expectedOwner = Path.Combine(products, "PresentationFramework.dll");
var before = Hash(fixture);
using var context = new PrivateContext(products);
var owner = context.LoadFromAssemblyPath(expectedOwner);
var relative = owner.GetType("System.Windows.Data.RelativeSource", true)!;
var mode = owner.GetType("System.Windows.Data.RelativeSourceMode", true)!;
var control = Activator.CreateInstance(relative, Enum.ToObject(mode, 0));
var healthy = control is not null && Convert.ToInt32(relative.GetProperty("Mode")!.GetValue(control)) == 0
    && ReferenceEquals(AssemblyLoadContext.GetLoadContext(owner), context) && !ReferenceEquals(context, AssemblyLoadContext.Default)
    && owner.Location == expectedOwner && Hash(owner.Location) == Hash(expectedOwner);
object? marker = null;
string? error = null;
try
{
    marker = context.LoadFromAssemblyPath(fixture).GetType("RelativeSourceCaller", true)!.GetMethod("Contract")!.Invoke(null, null);
}
catch (Exception failure) { error = failure.ToString(); }
var passed = healthy && error is null && marker is 31 && before == Hash(fixture);
Console.WriteLine(JsonSerializer.Serialize(new { passed, healthyControl = healthy, marker, error, fixture, fixtureSha256Before = before, fixtureSha256After = Hash(fixture), expectedOwner, ownerHash = Hash(owner.Location), privateContext = context.Name, scope = "Frozen genuine-reference source caller in actual private RPF implementation; separate healthy legacy-constructor control; no Microsoft implementation execution." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

static string Hash(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
internal sealed class PrivateContext(string products) : AssemblyLoadContext("relative-source-preflight", true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(products, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    public void Dispose() => Unload();
}
