using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace ManipulationsLoaderCallerV390;

// An independent application with framework references only. All product use is
// public AssemblyLoadContext/Assembly/Type APIs and public Manipulator2D contracts.
public static class Entry
{
    public static int Main()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly)!;
        string request = Environment.GetEnvironmentVariable("MANIPULATIONS_V390_REQUEST")!;
        var loaded = context.LoadFromAssemblyName(new AssemblyName(request));
        int? id = null;
        float? x = null, y = null;
        if (loaded.GetName().Name == "System.Windows.Input.Manipulations")
        {
            var type = loaded.GetType("System.Windows.Input.Manipulations.Manipulator2D", throwOnError: true)!;
            object value = type.GetConstructor([typeof(int), typeof(float), typeof(float)])!.Invoke([73, 12.5F, -4.25F]);
            id = (int)type.GetProperty("Id")!.GetValue(value)!;
            x = (float)type.GetProperty("X")!.GetValue(value)!;
            y = (float)type.GetProperty("Y")!.GetValue(value)!;
            if (id != 73 || x != 12.5F || y != -4.25F) throw new InvalidOperationException("Manipulator2D public value behavior differs.");
        }

        File.WriteAllText(Environment.GetEnvironmentVariable("MANIPULATIONS_V390_CALLER_OUTPUT")!, JsonSerializer.Serialize(new
        {
            request, identity = loaded.FullName, path = loaded.Location,
            mvid = loaded.ManifestModule.ModuleVersionId,
            applicationPath = typeof(Entry).Assembly.Location,
            sameApplicationContext = AssemblyLoadContext.GetLoadContext(loaded) == context,
            defaultContext = AssemblyLoadContext.GetLoadContext(loaded) == AssemblyLoadContext.Default,
            processId = Environment.ProcessId, applicationContext = context.Name,
            id, x, y,
        }));
        return 32;
    }
}
