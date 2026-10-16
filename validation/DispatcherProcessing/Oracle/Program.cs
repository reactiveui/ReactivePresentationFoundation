using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Text.Json;
var path = Path.GetFullPath(args[0]);
if (args.Length > 1 && args[1] == "metadata")
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var rows = reader.TypeDefinitions.Select(handle => reader.GetTypeDefinition(handle)).Where(t => reader.GetString(t.Namespace) == "System.Windows.Threading" && reader.GetString(t.Name) == "DispatcherProcessingDisabled").Select(t => new { name = reader.GetString(t.Name), attributes = t.Attributes.ToString(), methods = t.GetMethods().Select(h => reader.GetMethodDefinition(h)).Where(m => (m.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public).Select(m => new { name = reader.GetString(m.Name), attributes = m.Attributes.ToString(), signature = Convert.ToHexString(reader.GetBlobBytes(m.Signature)), customAttributes = m.GetCustomAttributes().Select(h => reader.GetCustomAttribute(h)).Select(a => a.Constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent : default).Where(h => h.Kind == HandleKind.TypeReference).Select(h => reader.GetTypeReference((TypeReferenceHandle)h)).Select(t => reader.GetString(t.Namespace) + "." + reader.GetString(t.Name)) }) });
    Console.WriteLine(JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
    return;
}
var alc = new AssemblyLoadContext("Official", isCollectible: true);
var asm = alc.LoadFromAssemblyPath(path);
var type = asm.GetType("System.Windows.Threading.DispatcherProcessingDisabled", true)!;
var dispatcherType = asm.GetType("System.Windows.Threading.Dispatcher", true)!;
var output = new List<object>();
void Observe(string name, Func<object?> call) {
 try { output.Add(new { name, value = call(), error = (string?)null }); }
 catch (Exception e) { while (e is TargetInvocationException && e.InnerException is not null) e = e.InnerException; output.Add(new { name, value = (object?)null, error = e.GetType().FullName, e.Message, inner = e.InnerException?.ToString() }); }
}
output.Add(new { name = "metadata", type = type.FullName, attributes = type.Attributes.ToString(), interfaces = type.GetInterfaces().Select(x => x.FullName), methods = type.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Select(x => x.ToString()), constructors=type.GetConstructors().Select(x=>x.ToString()) });
var value = Activator.CreateInstance(type)!;
var copy = Activator.CreateInstance(type)!;
Observe("default-hash", () => value.GetHashCode());
Observe("default-copy-hash-equality", () => value.GetHashCode() == copy.GetHashCode());
Observe("default-equals-default", () => value.Equals(copy));
Observe("default-equals-null", () => value.Equals(null));
Observe("default-equals-other-type", () => value.Equals("other"));
Observe("default-equality-operator", () => type.GetMethod("op_Equality")!.Invoke(null, [value, copy]));
Observe("default-inequality-operator", () => type.GetMethod("op_Inequality")!.Invoke(null, [value, copy]));
Observe("default-dispose", () => { type.GetMethod("Dispose")!.Invoke(value, null); return "ok"; });
Observe("default-repeat-dispose", () => { type.GetMethod("Dispose")!.Invoke(value, null); return "ok"; });
Observe("default-copy-dispose", () => { type.GetMethod("Dispose")!.Invoke(copy, null); return value.Equals(copy); });
Observe("default-foreign-thread-dispose", () =>
{
    Exception? error = null;
    var worker = new Thread(() =>
    {
        try { type.GetMethod("Dispose")!.Invoke(copy, null); }
        catch (Exception exception) { error = exception; }
    }) { IsBackground = true };
    worker.Start();
    if (!worker.Join(TimeSpan.FromSeconds(5))) throw new TimeoutException();
    if (error is not null) throw error;
    return "ok";
});
Observe("current-dispatcher-disable", () => { var d = dispatcherType.GetProperty("CurrentDispatcher")!.GetValue(null)!; return dispatcherType.GetMethod("DisableProcessing")!.Invoke(d, null); });
Console.WriteLine(JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }));
