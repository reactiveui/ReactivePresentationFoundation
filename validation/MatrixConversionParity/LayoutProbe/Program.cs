using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows.Media;
using MatrixConversionValidation;
AssemblyLoadContext.Default.Resolving += (_, name) => File.Exists(Path.Combine(AppContext.BaseDirectory,name.Name + ".dll")) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory,name.Name + ".dll")) : null;
Layout.Run();
static class Layout
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Run()
    {
        var actor = typeof(Matrix).Assembly;
        if(actor.Location != Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_ACTOR_PATH") || actor.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_MVID")!)) throw new InvalidOperationException("Actor identity mismatch.");
        var caller = typeof(Calls).Assembly;
        if(caller.Location != Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_CALLER_PATH") || caller.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_CALLER_MVID")!)) throw new InvalidOperationException("Canonical caller identity mismatch.");
        Console.WriteLine(JsonSerializer.Serialize(new { actor = actor.Location, actorMvid = actor.ManifestModule.ModuleVersionId, caller = caller.Location, callerMvid = caller.ManifestModule.ModuleVersionId, runtime = RuntimeInformation.FrameworkDescription, size = Marshal.SizeOf<Matrix>() },new JsonSerializerOptions { WriteIndented = true }));
    }
}
