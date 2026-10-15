using System.Reflection;
using System.Runtime.Loader;
var context = new ProbeContext(args[0], args[1]);
try
{
    var assembly = context.LoadFromAssemblyPath(args[2]);
    var result = assembly.GetType("SnapshotBinaryFixture", throwOnError: true)!.GetMethod("Verify")!.Invoke(null, null);
    if (!Equals(result, 1)) throw new InvalidOperationException("The unchanged WPF-metadata fixture did not succeed.");
    var facade = context.LoadFromAssemblyName(new AssemblyName("WindowsBase"));
    foreach (var name in new[] { "System.Windows.LocalValueEntry", "System.Windows.LocalValueEnumerator" })
    {
        var type = facade.GetType(name, throwOnError: true)!;
        if (type.Assembly.GetName().Name != "RPF.WindowsBase") throw new InvalidOperationException("The type did not forward to RPF.WindowsBase.");
        Console.WriteLine(name + " forwarded to " + type.Assembly.GetName().Name);
    }
    Console.WriteLine("PASS: WPF reference-metadata compiled fixture traversed a preserved portable snapshot through WindowsBase forwards.");
}
finally { context.Unload(); }
sealed class ProbeContext(string dependencies, string facade) : AssemblyLoadContext(isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var candidate = name.Name == "WindowsBase" ? facade : Path.Combine(dependencies, name.Name + ".dll");
        return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null;
    }
}
