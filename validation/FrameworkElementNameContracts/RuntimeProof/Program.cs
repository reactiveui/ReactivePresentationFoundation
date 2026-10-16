using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var runtime, var callerPath, var expectedPfHash]) throw new ArgumentException("Use private-runtime caller expected-PF-SHA.");
runtime = Path.GetFullPath(runtime);
var context = new PrivateContext(runtime);
var checks = new List<string>();
try
{
    using var reflectionScope = context.EnterContextualReflection();
    var framework = context.LoadFromAssemblyPath(Path.Combine(runtime, "PresentationFramework.dll"));
    if (Hash(framework.Location) != expectedPfHash || AssemblyLoadContext.GetLoadContext(framework) != context)
        throw new InvalidDataException("Actual PF owner/hash/context mismatch.");
    var caller = context.LoadFromAssemblyPath(Path.GetFullPath(callerPath));
    var calls = caller.GetType("ElementNameCalls", throwOnError: true)!;
    var element = framework.GetType("System.Windows.FrameworkElement", throwOnError: true)!;
    var button = framework.GetType("System.Windows.Controls.Button", throwOnError: true)!;
    var owner = Activator.CreateInstance(element)!;
    var derived = Activator.CreateInstance(button)!;
    object? Invoke(string method, params object?[] values) => calls.GetMethod(method)!.Invoke(null, values);
    void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidDataException(label);
        checks.Add(label);
    }
    var registered = Invoke("FindRegistered", owner);
    Check(registered is not null && ReferenceEquals(registered, Invoke("ForwardFind", owner, "registered")), "Actual explicit NameScope register/find uses same object");
    var second = new object();
    _ = Invoke("ForwardRegistration", owner, "second", second);
    Check(ReferenceEquals(second, Invoke("ForwardFind", owner, "second")), "Unchanged nullable registration and lookup caller is operational");
    _ = Invoke("ForwardRegistration", derived, "derived", second);
    Check(ReferenceEquals(second, Invoke("ForwardButton", derived, "derived")), "Unchanged inherited Button entrypoint preserves object identity");
    Check(Invoke("ForwardFind", owner, "missing") is null, "Unknown name returns null despite legacy-oblivious return contract");
    var duplicate = Error(() => Invoke("ForwardRegistration", owner, "second", new object()));
    Check(duplicate.Type == "System.ArgumentException" && ReferenceEquals(second, Invoke("ForwardFind", owner, "second")), "Duplicate error preserves prior registration");
    _ = Invoke("ForwardUnregister", owner, "second");
    Check(Invoke("ForwardFind", owner, "second") is null, "Unchanged unregister caller removes the actual registration");
    var missing = Error(() => Invoke("ForwardUnregister", owner, "second"));
    Check(missing.Type == "System.ArgumentException", "Missing unregister keeps existing failure policy");
    var nullFind = Error(() => Invoke("ForwardFind", owner, null));
    var nullRegister = Error(() => Invoke("ForwardRegistration", owner, "null", null));
    Check(nullFind.Type == "System.ArgumentNullException" && nullFind.ParamName == "name", "Nullable-forwarding source does not weaken runtime name validation");
    Check(nullRegister.Type == "System.ArgumentNullException" && nullRegister.ParamName == "scopedElement", "Nullable-forwarding source does not weaken runtime value validation");
    (string Type, string? ParamName)? foreign = null;
    var thread = new Thread(() => foreign = Error(() => Invoke("ForwardFind", owner, "registered"))) { IsBackground = true };
    thread.Start();
    Check(thread.Join(TimeSpan.FromSeconds(5)), "Physical foreign-thread operation completes within bound");
    Check(foreign?.Type == "System.InvalidOperationException", "Physical foreign-thread caller retains owner-thread rejection");
    var owners = context.Assemblies.Where(assembly => new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Contains(assembly.GetName().Name))
        .Select(assembly => new { name = assembly.GetName().Name, assembly = assembly.FullName, path = assembly.Location, sha256 = Hash(assembly.Location), privateContext = AssemblyLoadContext.GetLoadContext(assembly) == context }).OrderBy(value => value.name).ToArray();
    Check(new[] { "RPF.WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.All(name => owners.Any(owner => owner.name == name)) &&
        owners.All(value => value.privateContext && value.sha256 == Hash(Path.Combine(runtime, value.name + ".dll"))),
        "All required and observed RPF owners are private and match admitted runtime bytes");
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, marker = 31, runtime, caller = Path.GetFullPath(callerPath), callerSha256 = Hash(callerPath), checks,
        failures = new { duplicate, missing, nullFind, nullRegister, foreign }, owners,
        framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
        scope = "Actual unchanged genuine/SDK callable execution on private RPF; validation/thread policies compared before/after, not native WPF execution." }, new JsonSerializerOptions { WriteIndented = true, IncludeFields = true }));
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 1;
}
finally { context.Unload(); }

static (string Type, string? ParamName) Error(Action action)
{
    try { action(); }
    catch (Exception error)
    {
        while (error is TargetInvocationException { InnerException: { } inner }) error = inner;
        return (error.GetType().FullName!, (error as ArgumentException)?.ParamName);
    }
    throw new InvalidDataException("Expected an actual operation failure.");
}
static string Hash(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexStringLower(SHA256.HashData(stream));
}
sealed class PrivateContext(string directory) : AssemblyLoadContext("FE-name-boundary-private", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
