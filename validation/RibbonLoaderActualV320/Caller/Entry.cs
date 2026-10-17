using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace RibbonLoaderCallerV320;

// An independent application with framework references only. All product use is
// public AssemblyLoadContext/Assembly/Type APIs and public Ribbon contracts.
public static class Entry
{
    public static int Main()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly)!;
        string request = Environment.GetEnvironmentVariable("RIBBON_V320_REQUEST")!;
        var loaded = context.LoadFromAssemblyName(new AssemblyName(request));
        double? value = null;
        bool? absolute = null;
        if (loaded.GetName().Name == "System.Windows.Controls.Ribbon")
        {
            var type = loaded.GetType("System.Windows.Controls.Ribbon.RibbonControlLength", throwOnError: true)!;
            object length = type.GetConstructor([typeof(double)])!.Invoke([12.5D]);
            value = (double)type.GetProperty("Value")!.GetValue(length)!;
            absolute = (bool)type.GetProperty("IsAbsolute")!.GetValue(length)!;
            if (value != 12.5D || absolute != true) throw new InvalidOperationException("Ribbon public pixel-length behavior differs.");
        }

        File.WriteAllText(Environment.GetEnvironmentVariable("RIBBON_V320_CALLER_OUTPUT")!, JsonSerializer.Serialize(new
        {
            request, identity = loaded.FullName, path = loaded.Location,
            mvid = loaded.ManifestModule.ModuleVersionId,
            applicationPath = typeof(Entry).Assembly.Location,
            sameApplicationContext = AssemblyLoadContext.GetLoadContext(loaded) == context,
            defaultContext = AssemblyLoadContext.GetLoadContext(loaded) == AssemblyLoadContext.Default,
            value, absolute,
        }));
        return 32;
    }
}
