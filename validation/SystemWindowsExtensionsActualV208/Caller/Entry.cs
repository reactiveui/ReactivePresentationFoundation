using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace ExtensionsBoundaryCallerV208;

// Independently authored public-only application. No product source or private
// product reflection is used. The application has no Microsoft owner references.
public static class Entry
{
    public static int Main()
    {
        string mode = Environment.GetEnvironmentVariable("EXTENSIONS_V208_MODE") ?? "extensions";
        if (mode == "native-fallback") return NativeMethods.MissingNative();
        if (mode == "native-resolved") return NativeMethods.NativePid() > 0 ? 23 : -1;
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly)!;
        string? replacement = Environment.GetEnvironmentVariable("EXTENSIONS_V208_DEPS_REPLACEMENT");
        if (replacement is not null) File.Copy(replacement, Path.ChangeExtension(typeof(Entry).Assembly.Location, ".deps.json"), overwrite: true);
        string request = Environment.GetEnvironmentVariable("EXTENSIONS_V208_REQUEST") ?? "System.Windows.Extensions";
        var assembly = context.LoadFromAssemblyName(new AssemblyName(request));
        if (mode == "assembly") return assembly.GetName().Name == request.Split(',')[0] ? 19 : -1;
        if (AssemblyLoadContext.GetLoadContext(assembly) != context) throw new InvalidOperationException("Extensions escaped the application context.");
        var type = assembly.GetType("System.Xaml.Permissions.XamlAccessLevel", throwOnError: true)!;
        var name = new AssemblyName("V208.PublicCaller, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null");
        var access = type.GetMethod("AssemblyAccessTo", new[] { typeof(AssemblyName) })!.Invoke(null, new object[] { name });
        var observed = (AssemblyName)type.GetProperty("AssemblyAccessToAssemblyName")!.GetValue(access)!;
        if (observed.FullName != name.FullName) throw new InvalidOperationException("Public AccessLevel factory/property result changed.");
        string output = Environment.GetEnvironmentVariable("EXTENSIONS_V208_CALLER_OUTPUT")!;
        File.WriteAllText(output, JsonSerializer.Serialize(new
        {
            path = assembly.Location,
            mvid = assembly.ManifestModule.ModuleVersionId,
            identity = assembly.FullName,
            applicationPath = typeof(Entry).Assembly.Location,
            sameApplicationContext = AssemblyLoadContext.GetLoadContext(assembly) == context,
            defaultContext = context == AssemblyLoadContext.Default,
            publicFactoryAssembly = observed.FullName,
        }));
        return 17;
    }

}
