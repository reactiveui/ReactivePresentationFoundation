using System.ComponentModel;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using RPF.Geometry.Discovery;

namespace NameCompatibilityFixture;

public static class KnownSignatureGaps
{
    public static int ConverterDelayedLoad() => Observe("delayed", preload: false, contextual: false);
    public static int ConverterAfterExplicitLoad() => Observe("preloaded", preload: true, contextual: false);
    public static int ConverterContextualReflection() => Observe("contextual", preload: false, contextual: true);

    private static int Observe(string label, bool preload, bool contextual)
    {
        var loads = new List<object>();
        void Loaded(object? sender, AssemblyLoadEventArgs args) => loads.Add(Identity(args.LoadedAssembly));
        var before = AppDomain.CurrentDomain.GetAssemblies().Select(Identity).ToArray();
        var valueAssembly = typeof(ScalarValue).Assembly;
        var context = AssemblyLoadContext.GetLoadContext(valueAssembly)!;
        AppDomain.CurrentDomain.AssemblyLoad += Loaded;
        Type? converterType = null;
        object? converted = null;
        object? error = null;
        var success = false;
        try
        {
            if (preload) context.LoadFromAssemblyName(new AssemblyName("RPF.Geometry.Discovery.Converter"));
            using var scope = contextual ? context.EnterContextualReflection() : default(AssemblyLoadContext.ContextualReflectionScope);
            var converter = TypeDescriptor.GetConverter(typeof(ScalarValue));
            converterType = converter.GetType();
            converted = converter.ConvertFromInvariantString("3.5");
            success = converterType.FullName == "RPF.Geometry.Discovery.Converters.ScalarValueConverter"
                && converterType.Assembly.GetName().Name == "RPF.Geometry.Discovery.Converter"
                && ReferenceEquals(AssemblyLoadContext.GetLoadContext(converterType.Assembly), context)
                && converted is ScalarValue { Amount: 3.5 }
                && converter.ConvertToInvariantString(converted) == "3.5";
        }
        catch (Exception exception) { error = new { type = exception.GetType().FullName, exception.Message }; }
        finally { AppDomain.CurrentDomain.AssemblyLoad -= Loaded; }
        var output = Environment.GetEnvironmentVariable("RPF_GEOMETRY_DISCOVERY_REPORT_DIRECTORY") ?? throw new InvalidOperationException("Set a new report directory.");
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, label + ".json"), JsonSerializer.Serialize(new
        {
            scope = "Functional split-assembly loader control, not WPF geometry parity.", label, preload, contextual, success,
            valueAssembly = Identity(valueAssembly), converterAssembly = converterType is null ? null : Identity(converterType.Assembly),
            convertedType = converted?.GetType().AssemblyQualifiedName, error, before, loads,
        }, new JsonSerializerOptions { WriteIndented = true }));
        return success ? 31 : 0;
    }

    private static object Identity(Assembly assembly) => new
    {
        name = assembly.FullName, context = AssemblyLoadContext.GetLoadContext(assembly)?.Name,
        isDefault = ReferenceEquals(AssemblyLoadContext.GetLoadContext(assembly), AssemblyLoadContext.Default),
    };
}
