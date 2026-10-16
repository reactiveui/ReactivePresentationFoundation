using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var products = Path.GetFullPath(args[0]);
var fixture = Path.GetFullPath(args[1]);
var expectedOwner = Path.Combine(products, "RPF.WindowsBase.dll");
var fixtureBefore = Hash(fixture);
var expectedHash = Hash(expectedOwner);
using var context = new PrivateContext(products);
string? parameterName = null;
string? actualOwner = null;
string? ownerHash = null;
bool privateOwner = false;
Exception? error = null;
try
{
    context.LoadFromAssemblyPath(Path.Combine(products, "WindowsBase.dll"));
    var assembly = context.LoadFromAssemblyPath(fixture);
    var type = assembly.GetType("DependencyObjectHookFixture.Caller", true)!;
    var target = Activator.CreateInstance(type)!;
    var report = type.GetMethod("Report")!;
    var owner = type.BaseType!;
    actualOwner = owner.Assembly.Location;
    ownerHash = Hash(actualOwner);
    privateOwner = ReferenceEquals(AssemblyLoadContext.GetLoadContext(owner.Assembly), context) && !ReferenceEquals(context, AssemblyLoadContext.Default);
    parameterName = owner.GetMethod("OnPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!.GetParameters()[0].Name;
    report.Invoke(target, [Activator.CreateInstance(report.GetParameters()[0].ParameterType)]);
}
catch (Exception failure) { error = failure; }
var fixtureAfter = Hash(fixture);
var passed = error is null && privateOwner && actualOwner == expectedOwner && ownerHash == expectedHash && fixtureBefore == fixtureAfter && parameterName == args[2];
Console.WriteLine(JsonSerializer.Serialize(new { passed, marker = passed ? 31 : 0, fixture, fixtureBefore, fixtureAfter, actualOwner, expectedOwner, expectedHash, ownerHash, privateOwner, parameterName, error = error?.ToString(), scope = "The same compiled library invokes its real protected hook via Report in a private RPF context, before and after the parameter-name-only change. Default value-type argument is a continuity control, not native WPF policy certification. No Microsoft reference assembly executes." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
internal sealed class PrivateContext(string products) : AssemblyLoadContext("rpf-hook-private", true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(products, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
    public void Dispose() => Unload();
}
