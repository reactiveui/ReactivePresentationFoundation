using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using SavedAmbientContextHarness;
using TUnit.Core;

public sealed class FocusedCalls
{
    [Test]
    public void WholeOfficialCallerRunsInProcess()
    {
        var directory = Environment.GetEnvironmentVariable("SAVED_AMBIENT_ACTOR_DIR")
            ?? throw new InvalidOperationException("Set SAVED_AMBIENT_ACTOR_DIR to the absolute candidate closure.");
        if (!Path.IsPathFullyQualified(directory)) throw new InvalidDataException("Actor directory must be absolute.");
        var bindings = new ActorBindings(directory, "candidate");
        Assembly? Resolve(AssemblyLoadContext context, AssemblyName name)
        {
            var path = bindings.Resolve(name);
            if (path is null) return null;
            var assembly = context.LoadFromAssemblyPath(path);
            bindings.Record(assembly);
            return assembly;
        }
        AssemblyLoadContext.Default.Resolving += Resolve;
        try
        {
            // Bind actor assemblies before JIT compiles the direct official-caller invocation.
            foreach (var name in new[] { "WindowsBase", "System.Xaml", "PresentationCore", "PresentationFramework" })
            {
                var path = Path.Combine(bindings.Directory, name + ".dll");
                if (File.Exists(path)) bindings.Record(AssemblyLoadContext.Default.LoadFromAssemblyPath(path));
            }
            var labels = RunCaller();
            if (string.IsNullOrWhiteSpace(labels)) throw new InvalidDataException("Calls.Run returned no labels.");
            Console.WriteLine(labels);
            bindings.Validate(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && new[] { "System.Xaml", "WindowsBase", "PresentationCore", "PresentationFramework", "SavedAmbientContext.V1337" }.Contains(a.GetName().Name)));
        }
        finally { AssemblyLoadContext.Default.Resolving -= Resolve; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string RunCaller() => SavedAmbientContextV1337.Calls.Run();
}
