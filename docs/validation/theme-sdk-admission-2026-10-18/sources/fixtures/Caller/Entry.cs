using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace NextEnumAdmissionCaller;

/// <summary>Framework-only caller entered through the actual public compatibility host.</summary>
public static class Entry
{
    public static int Main()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly)!;
        var owner = context.LoadFromAssemblyName(new AssemblyName(Environment.GetEnvironmentVariable("NEXT_ENUM_REQUEST")!));
        File.WriteAllText(Environment.GetEnvironmentVariable("NEXT_ENUM_OBSERVATION")!, JsonSerializer.Serialize(new
        {
            identity = owner.FullName, path = owner.Location, mvid = owner.ManifestModule.ModuleVersionId,
            sameApplicationContext = AssemblyLoadContext.GetLoadContext(owner) == context,
            defaultContext = AssemblyLoadContext.GetLoadContext(owner) == AssemblyLoadContext.Default,
            processId = Environment.ProcessId,
        }));
        return 31;
    }
}
