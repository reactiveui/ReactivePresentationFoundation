using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 3 || args[0] is not ("default" or "shared-collectible"))
    throw new ArgumentException("Usage: ContextHost default|shared-collectible actor.dll frozen-caller.dll");

string mode = args[0], actorPath = Path.GetFullPath(args[1]), callerPath = Path.GetFullPath(args[2]);
var actor = AssemblyLoadContext.Default.LoadFromAssemblyPath(actorPath);
AssemblyLoadContext? callerContext = mode == "shared-collectible" ? new SharedActorContext(actor) : null;
var caller = (callerContext ?? AssemblyLoadContext.Default).LoadFromAssemblyPath(callerPath);
using (callerContext?.EnterContextualReflection())
{
    // The original unchanged caller's public Run entry point executes exactly once.
    string result = (string)caller.GetType("PivotReferenceCalls", true)!
        .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        mode,
        actor = Identity(actor),
        caller = Identity(caller),
        result,
        bindings = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic)
            .OrderBy(a => a.FullName, StringComparer.Ordinal).Select(Identity).ToArray(),
    }));
}

static object Identity(Assembly assembly) => new
{
    name = assembly.FullName,
    path = assembly.Location,
    mvid = assembly.ManifestModule.ModuleVersionId,
    sha256 = string.IsNullOrEmpty(assembly.Location) ? null
        : Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))),
    context = AssemblyLoadContext.GetLoadContext(assembly)?.Name,
    collectible = assembly.IsCollectible,
};

sealed class SharedActorContext(Assembly actor) : AssemblyLoadContext("PivotCallerSharedActorDiagnostic", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        if (name.Name == actor.GetName().Name)
        {
            if (name.FullName != actor.FullName)
                throw new InvalidOperationException("Caller actor reference differs from loaded actor identity.");
            return actor;
        }

        // BCL binding follows the default runtime; no product source or replacement caller is loaded.
        return null;
    }
}
