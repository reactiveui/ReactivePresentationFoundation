using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

internal static class Program
{
    private static readonly List<object> Rows = [];
    private static void Main(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "System.Xaml" ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        Observe();
        File.WriteAllText(args[1], JsonSerializer.Serialize(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows = Rows }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void Record(string name, Func<object?> operation)
    {
        try { Rows.Add(new { name, result = operation(), exception = (string?)null, parameter = (string?)null }); }
        catch (Exception e) { Rows.Add(new { name, result = (object?)null, exception = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName }); }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Observe()
    {
        var id = new AttachableMemberIdentifier(typeof(Program), "Value");
        foreach (var target in new object?[] { null, new object(), new Store() })
        {
            var prefix = target is null ? "null" : target is Store ? "store" : "plain";
            foreach (var key in new[] { (AttachableMemberIdentifier?)null, id })
            {
                var label = prefix + (key is null ? "/nullkey/" : "/key/");
                Record(label + "count", () => AttachablePropertyServices.GetAttachedPropertyCount(target));
                Record(label + "get", () => new { found = AttachablePropertyServices.TryGetProperty(target, key, out object value), value });
                Record(label + "get-int", () => new { found = AttachablePropertyServices.TryGetProperty<int>(target, key, out var value), value });
                Record(label + "remove", () => AttachablePropertyServices.RemoveProperty(target, key));
                Record(label + "set", () => { AttachablePropertyServices.SetProperty(target, key, "text"); return null; });
                Record(label + "get-after", () => new { found = AttachablePropertyServices.TryGetProperty(target, key, out object value), value });
                Record(label + "get-int-after", () => new { found = AttachablePropertyServices.TryGetProperty<int>(target, key, out var value), value });
            }
            foreach (var array in new KeyValuePair<AttachableMemberIdentifier, object>[]?[] { null, [], new KeyValuePair<AttachableMemberIdentifier, object>[1], new KeyValuePair<AttachableMemberIdentifier, object>[3] })
            foreach (var index in new[] { -1, 0, 1, 4 })
                Record(prefix + "/copy/" + (array is null ? "null" : array.Length) + "/" + index, () => { AttachablePropertyServices.CopyPropertiesTo(target, array, index); return array?.Select(p => new { key = p.Key?.MemberName, p.Value }).ToArray(); });
            if (target is Store s) Rows.Add(new { calls = s.Calls });
        }
        foreach (var initial in new object?[] { null, "text", 23, (short)3 })
        {
            var target = new object();
            AttachablePropertyServices.SetProperty(target, id, initial);
            Record("typed/" + (initial?.GetType().Name ?? "null") + "/object", () => new { found = AttachablePropertyServices.TryGetProperty(target, id, out object value), value });
            Record("typed/" + (initial?.GetType().Name ?? "null") + "/string", () => new { found = AttachablePropertyServices.TryGetProperty<string>(target, id, out var value), value });
            Record("typed/" + (initial?.GetType().Name ?? "null") + "/int", () => new { found = AttachablePropertyServices.TryGetProperty<int>(target, id, out var value), value });
            Record("typed/" + (initial?.GetType().Name ?? "null") + "/nullable", () => new { found = AttachablePropertyServices.TryGetProperty<int?>(target, id, out var value), value });
        }
        foreach (var state in new[] { "fresh", "populated", "removed" })
        {
            var target = new object();
            if (state != "fresh") AttachablePropertyServices.SetProperty(target, id, 1);
            if (state == "removed") AttachablePropertyServices.RemoveProperty(target, id);
            Record(state + "/null-get", () => AttachablePropertyServices.TryGetProperty(target, null, out object value));
            Record(state + "/null-remove", () => AttachablePropertyServices.RemoveProperty(target, null));
            Record(state + "/null-copy", () => { AttachablePropertyServices.CopyPropertiesTo(target, null, -1); return null; });
        }
        foreach (var found in new[] { false, true })
        foreach (var value in new object?[] { null, "custom", 4 })
        {
            var store = new OutcomeStore(found, value);
            Record("outcome/" + found + "/" + value + "/object", () => new { found = AttachablePropertyServices.TryGetProperty(store, id, out object result), value = result });
            Record("outcome/" + found + "/" + value + "/int", () => new { found = AttachablePropertyServices.TryGetProperty<int>(store, id, out var result), value = result });
        }
        var interfaceMap = typeof(Store).GetInterfaceMap(typeof(IAttachedPropertyStore));
        var provider = new Provider();
        Record("provider/set", () => { AttachablePropertyServices.SetProperty(provider, id, "attached"); return null; });
        Record("provider/count", () => AttachablePropertyServices.GetAttachedPropertyCount(provider));
        Record("provider/get", () => new { found = AttachablePropertyServices.TryGetProperty(provider, id, out object value), value });
        Record("provider/remove", () => AttachablePropertyServices.RemoveProperty(provider, id));
        Rows.Add(new { fixture = "Store", interfaceMethods = interfaceMap.InterfaceMethods.Select(m => new { m.Name, flags = m.Attributes.ToString() }).ToArray(), implementationMethods = interfaceMap.TargetMethods.Select(m => new { m.Name, flags = m.Attributes.ToString() }).ToArray() });
        foreach (var type in new[] { typeof(AttachablePropertyServices), typeof(IAttachedPropertyStore) })
        {
            var nrt = new NullabilityInfoContext();
            Rows.Add(new { declaration = type.FullName, flags = type.Attributes.ToString(), methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(m => new { m.Name, flags = m.Attributes.ToString(), returns = m.ReturnType.ToString(), returnNrt = nrt.Create(m.ReturnParameter).ReadState.ToString(), parameters = m.GetParameters().Select(p => new { p.Name, type = p.ParameterType.ToString(), flags = p.Attributes.ToString(), read = nrt.Create(p).ReadState.ToString(), write = nrt.Create(p).WriteState.ToString() }).ToArray() }).OrderBy(m => m.Name).ToArray() });
        }
    }

    private sealed class Store : IAttachedPropertyStore
    {
        public List<string> Calls { get; } = [];
        public int PropertyCount { get { Calls.Add("count"); return 7; } }
        public void CopyPropertiesTo(KeyValuePair<AttachableMemberIdentifier, object>[] array, int index) => Calls.Add("copy:" + (array is null ? "null" : array.Length) + ":" + index);
        public bool RemoveProperty(AttachableMemberIdentifier attachableMemberIdentifier) { Calls.Add("remove:" + attachableMemberIdentifier?.MemberName); return true; }
        public void SetProperty(AttachableMemberIdentifier attachableMemberIdentifier, object value) => Calls.Add("set:" + attachableMemberIdentifier?.MemberName + ":" + value);
        public bool TryGetProperty(AttachableMemberIdentifier attachableMemberIdentifier, out object value) { Calls.Add("get:" + attachableMemberIdentifier?.MemberName); value = "custom"; return true; }
    }

    private sealed class OutcomeStore(bool found, object? result) : IAttachedPropertyStore
    {
        public int PropertyCount => 0;
        public void CopyPropertiesTo(KeyValuePair<AttachableMemberIdentifier, object>[] array, int index) { }
        public bool RemoveProperty(AttachableMemberIdentifier attachableMemberIdentifier) => false;
        public void SetProperty(AttachableMemberIdentifier attachableMemberIdentifier, object value) { }
        public bool TryGetProperty(AttachableMemberIdentifier attachableMemberIdentifier, out object? value) { value = result; return found; }
    }

    private sealed class Provider : IServiceProvider
    {
        public object GetService(Type serviceType) => throw new InvalidOperationException("Unexpected service lookup.");
    }
}
