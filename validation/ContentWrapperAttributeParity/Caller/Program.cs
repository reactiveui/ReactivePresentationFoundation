using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows.Markup;

var actor = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "System.Xaml" ? AssemblyLoadContext.Default.LoadFromAssemblyPath(actor) : null;
Run(args);

[MethodImpl(MethodImplOptions.NoInlining)]
static void Run(string[] arguments)
{
    if (arguments.Length > 2)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(arguments[2]));
        foreach (var entry in manifest.RootElement.GetProperty("files").EnumerateArray())
        {
            if (!entry.GetProperty("execution").GetString()!.EndsWith(".dll", StringComparison.Ordinal)) continue;
            var path = entry.GetProperty("execution").GetString()!;
            var assembly = path.EndsWith("System.Xaml.dll", StringComparison.Ordinal) ? typeof(ContentWrapperAttribute).Assembly : typeof(Program).Assembly;
            if (assembly.Location != path || assembly.ManifestModule.ModuleVersionId.ToString() != entry.GetProperty("mvid").GetString()) throw new InvalidOperationException("Runtime path/MVID mismatch");
        }
    }
    var rows = new List<object>();
    var dynamicA = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("WrapperA"), AssemblyBuilderAccess.Run).DefineDynamicModule("A").DefineType("Same.Name").CreateType()!;
    var dynamicB = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("WrapperB"), AssemblyBuilderAccess.Run).DefineDynamicModule("B").DefineType("Same.Name").CreateType()!;
    Type?[] types = [null, typeof(string), typeof(int), typeof(List<>), typeof(int[]), dynamicA, dynamicB];
    foreach (var type in types)
    {
        var first = new ContentWrapperAttribute(type!);
        var equal = new ContentWrapperAttribute(type!);
        var other = new ContentWrapperAttribute(typeof(decimal));
        rows.Add(new { kind="value", name=type?.AssemblyQualifiedName, retains=ReferenceEquals(type, first!.ContentWrapper), self=first!.Equals(first), equal=first!.Equals(equal), other=first!.Equals(other), nullEqual=first!.Equals(null), wrong=first!.Equals("wrong"), match=first!.Match(equal), defaultValue=first!.IsDefaultAttribute(), hash=Capture(() => first!.GetHashCode()), hashZero=Capture(() => first!.GetHashCode() == 0), idSelf=Capture(() => ReferenceEquals(first, first!.TypeId)), hashEqual=Capture(() => first!.GetHashCode() == equal.GetHashCode()), hashType=Capture(() => first!.GetHashCode() == type!.GetHashCode()), id=Capture(() => first!.TypeId.ToString()), repeatedId=Capture(() => ReferenceEquals(first!.TypeId, first!.TypeId)), sharedId=Capture(() => ReferenceEquals(first!.TypeId, equal.TypeId)), equalId=Capture(() => Equals(first!.TypeId, equal.TypeId)), idType=Capture(() => first!.TypeId.GetType().FullName) });
    }
    var a = new ContentWrapperAttribute(dynamicA);
    var b = new ContentWrapperAttribute(dynamicB);
    rows.Add(new { kind="type-identity", equal=a.Equals(b), idEqual=Equals(a.TypeId,b.TypeId), equalTypeName=dynamicA.FullName == dynamicB.FullName });
    var usage=typeof(ContentWrapperAttribute).GetCustomAttribute<AttributeUsageAttribute>()!;
    rows.Add(new {kind="declaration", targets=usage.ValidOn.ToString(), usage.AllowMultiple, usage.Inherited, direct=typeof(Derived).GetCustomAttributes<ContentWrapperAttribute>(false).Select(x=>x.ContentWrapper?.FullName).ToArray(), inherited=typeof(Derived).GetCustomAttributes<ContentWrapperAttribute>(true).Select(x=>x.ContentWrapper?.FullName).ToArray(), repeated=typeof(Base).GetCustomAttributes<ContentWrapperAttribute>(false).Select(x=>x.ContentWrapper?.FullName).ToArray()});
    File.WriteAllText(arguments[1],JsonSerializer.Serialize(rows,new JsonSerializerOptions {WriteIndented=true}));
}
static object Capture(Func<object?> action)
{
    try { var value=action(); return new { value=value is int ? "integer" : value, error=(string?)null }; }
    catch(Exception exception) { return new {value=(object?)null,error=exception.GetType().FullName}; }
}
[ContentWrapper(typeof(string)), ContentWrapper(typeof(int)), ContentWrapper(typeof(string)), ContentWrapper(null!)]
class Base { }
[ContentWrapper(typeof(decimal))]
sealed class Derived : Base { }
