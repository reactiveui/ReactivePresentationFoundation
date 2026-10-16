using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

internal static class Program
{
    private static void Main(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "System.Xaml" ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        File.WriteAllText(args[1], JsonSerializer.Serialize(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows = Observe() }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object[] Observe()
    {
        var rows = new List<object>();
        string?[] names = [null, "", " ", "Member", "bad\0name", "日本語", new string('n', 4096)];
        foreach (var name in names)
        {
            var first = new DependsOnAttribute(name);
            var equal = new DependsOnAttribute(name is null ? null : new string(name.ToCharArray()));
            var different = new DependsOnAttribute("different");
            rows.Add(new { kind = "value", input = name, first.Name, retainsName = ReferenceEquals(name, first.Name),
                typeIdIsSelf = ReferenceEquals(first.TypeId, first), repeatedId = ReferenceEquals(first.TypeId, first.TypeId),
                sharedId = ReferenceEquals(first.TypeId, equal.TypeId), equalId = Equals(first.TypeId, equal.TypeId),
                equals = first.Equals(equal), different = first.Equals(different), nullEquals = first.Equals(null),
                wrongType = first!.Equals(name), equalHash = first.GetHashCode() == equal.GetHashCode(),
                matches = first.Match(equal), defaultAttribute = first.IsDefaultAttribute() });
        }
        var type = typeof(DependsOnAttribute);
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
        var nrt = new NullabilityInfoContext();
        rows.Add(new { kind = "declaration", validOn = usage.ValidOn.ToString(), usage.AllowMultiple, usage.Inherited,
            nameNrt = nrt.Create(type.GetProperty("Name")!).ReadState.ToString(),
            typeIdNrt = nrt.Create(type.GetProperty("TypeId")!).ReadState.ToString(),
            parameterNrt = nrt.Create(type.GetConstructor([typeof(string)])!.GetParameters()[0]).ReadState.ToString(),
            inheritedNames = typeof(Derived).GetProperty("Value")!.GetCustomAttributes<DependsOnAttribute>(true).Select(a => a.Name).ToArray(),
            methodNames = typeof(Base).GetMethod("Method")!.GetCustomAttributes<DependsOnAttribute>().Select(a => a.Name).ToArray() });
        return rows.ToArray();
    }

    private class Base
    {
        [DependsOn("A"), DependsOn("B"), DependsOn("A")]
        public virtual string Value => "";
        [DependsOn("Value"), DependsOn(null)]
        public void Method() { }
    }
    private sealed class Derived : Base
    {
        [DependsOn("C")]
        public override string Value => "";
    }
}
