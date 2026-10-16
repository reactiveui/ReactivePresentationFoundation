using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

internal static class Program
{
    private static readonly List<object> Rows = [];
    private static void Main(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        var context = new SubjectContext(path);
        var caller = context.LoadFromAssemblyPath(Assembly.GetExecutingAssembly().Location);
        var rows = caller.GetType("Program")!.GetMethod("Observe", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null);
        File.WriteAllText(args[1], JsonSerializer.Serialize(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows }, new JsonSerializerOptions { WriteIndented = true }));
    }
    private sealed class SubjectContext(string path) : AssemblyLoadContext(true)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            var candidate = name.Name == "WindowsBase" ? path : Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll");
            return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null;
        }
    }
    private static void Record(string name, Func<object?> operation)
    {
        try { Rows.Add(new { name, result = operation(), exception = (string?)null, parameter = (string?)null }); }
        catch (Exception e) { Rows.Add(new { name, result = (object?)null, exception = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName }); }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object Observe()
    {
        var provider = new ServiceProviders();
        Record("fresh/missing", () => provider.GetService(typeof(string)));
        Record("fresh/null-get", () => provider.GetService(null));
        Record("null-both", () => { provider.AddService(null, null); return null; });
        Record("null-type", () => { provider.AddService(null, new object()); return null; });
        Record("null-service", () => { provider.AddService(typeof(string), null); return null; });
        var service = new object();
        Record("add", () => { provider.AddService(typeof(string), service); return null; });
        Record("get/identity", () => ReferenceEquals(provider.GetService(typeof(string)), service));
        Record("interface/identity", () => ReferenceEquals(((IServiceProvider)provider).GetService(typeof(string)), service));
        Record("populated/missing", () => provider.GetService(typeof(int)));
        Record("populated/null-get", () => provider.GetService(null));
        Record("duplicate/same", () => { provider.AddService(typeof(string), service); return null; });
        Record("duplicate/different", () => { provider.AddService(typeof(string), new object()); return null; });
        Record("duplicate/null", () => { provider.AddService(typeof(string), null); return null; });
        Record("duplicate/preserved", () => ReferenceEquals(provider.GetService(typeof(string)), service));
        Record("independent/empty", () => new ServiceProviders().GetService(typeof(string)));
        Record("provider/key", () => provider.GetService(typeof(IServiceProvider)));
        Record("add/self", () => { provider.AddService(typeof(IServiceProvider), provider); return ReferenceEquals(provider.GetService(typeof(IServiceProvider)), provider); });
        Record("unrelated/object", () => provider.GetService(typeof(object)));
        Record("many", () => { foreach (var type in new[] { typeof(int), typeof(bool), typeof(decimal), typeof(Uri), typeof(DateTime) }) provider.AddService(type, service); return ReferenceEquals(provider.GetService(typeof(DateTime)), service); });
        var equal = new EqualService();
        var equalProvider = new ServiceProviders();
        equalProvider.AddService(typeof(int), equal);
        Record("duplicate/equal-object", () => { equalProvider.AddService(typeof(int), new EqualService()); return null; });
        var counted = new ReenteringType(typeof(double));
        var countedProvider = new ServiceProviders();
        Record("hash/add", () => { countedProvider.AddService(counted, service); return counted.Calls; });
        Record("hash/duplicate", () => { countedProvider.AddService(counted, service); return counted.Calls; });
        Record("hash/get", () => { _ = countedProvider.GetService(counted); return counted.Calls; });
        var wrapped = new TypeDelegator(typeof(string));
        Record("wrapped/get", () => ReferenceEquals(provider.GetService(wrapped), service));
        Record("wrapped/duplicate", () => { provider.AddService(wrapped, service); return null; });
        var wrappedDifferent = new ServiceProviders();
        var newer = new object();
        wrappedDifferent.AddService(typeof(string), service);
        wrappedDifferent.AddService(wrapped, newer);
        Record("wrapped/runtime-after-add", () => ReferenceEquals(wrappedDifferent.GetService(typeof(string)), newer));
        Record("wrapped/wrapper-after-add", () => ReferenceEquals(wrappedDifferent.GetService(wrapped), newer));
        var second = new ServiceProviders();
        Record("wrapped/add", () => { second.AddService(wrapped, service); return ReferenceEquals(second.GetService(typeof(string)), service); });
        var custom = new ReenteringType(typeof(int));
        var reentrant = new ServiceProviders();
        custom.Callback = () => reentrant.GetService(typeof(string));
        Record("reentry", () => { reentrant.AddService(custom, service); return ReferenceEquals(reentrant.GetService(custom), service); });
        Record("reentry/calls", () => custom.Calls);
        return Rows;
    }
    private sealed class EqualService
    {
        public override bool Equals(object? other) => other is EqualService;
        public override int GetHashCode() => 1;
    }
    private sealed class ReenteringType(Type type) : TypeDelegator(type)
    {
        public Func<object?>? Callback { get; set; }
        public int Calls { get; private set; }
        public override int GetHashCode() { Calls++; _ = Callback?.Invoke(); return base.GetHashCode(); }
    }
}
