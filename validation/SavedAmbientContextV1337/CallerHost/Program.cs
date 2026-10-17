using System.Reflection;
using System.Runtime.Loader;
using SavedAmbientContextHarness;

try
{
    if (args.Length != 3) throw new ArgumentException("CallerHost ACTOR_DIR CALLER_DLL ORIGIN(candidate|genuine)");
    var actor = new ActorBindings(args[0], args[2]);
    var caller = Path.GetFullPath(args[1]);
    var context = new ClosureContext(actor, caller);
    // Preload the physical closure for identity checks; loading alone is not behavior coverage.
    foreach (var name in new[] { "WindowsBase", "System.Xaml", "PresentationCore", "PresentationFramework" })
    {
        var path = Path.Combine(actor.Directory, name + ".dll");
        if (File.Exists(path)) actor.Record(context.LoadFromAssemblyPath(path));
    }
    var assembly = context.LoadFromAssemblyPath(caller);
    actor.Record(assembly);
    var method = assembly.GetType("SavedAmbientContextV1337.Calls", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes)
        ?? throw new MissingMethodException("public SavedAmbientContextV1337.Calls.Run()");
    if (method.ReturnType != typeof(string)) throw new InvalidDataException("Calls.Run must return string.");
    var labels = (string?)method.Invoke(null, null) ?? throw new InvalidDataException("Calls.Run returned null.");
    actor.Validate(context.Assemblies);
    Console.WriteLine(labels);
    return 0;
}
catch (Exception error)
{
    while (error is TargetInvocationException { InnerException: not null } invocation) error = invocation.InnerException!;
    Console.Error.WriteLine(error);
    return 1;
}

sealed class ClosureContext(ActorBindings actor, string caller) : AssemblyLoadContext("SavedAmbientContext.Actor", isCollectible: false)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = actor.Resolve(name);
        if (path is null && name.Name == Path.GetFileNameWithoutExtension(caller)) path = caller;
        if (path is null) return null;
        var assembly = LoadFromAssemblyPath(path);
        actor.Record(assembly);
        return assembly;
    }
    protected override nint LoadUnmanagedDll(string name)
    {
        var path = Path.Combine(actor.Directory, name);
        return File.Exists(path) ? LoadUnmanagedDllFromPath(path) : 0;
    }
}
