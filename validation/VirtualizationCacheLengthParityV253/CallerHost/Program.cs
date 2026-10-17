using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var actor = Path.GetFullPath(args[0]);
var caller = Path.GetFullPath(args[1]);
var context = new ActorContext(Path.GetDirectoryName(actor)!);
var product = context.LoadFromAssemblyPath(actor);
var consumer = context.LoadFromAssemblyPath(caller);
using var scope = context.EnterContextualReflection();
try
{
    var result = consumer.GetType("VirtualizationCacheLengthReferenceCalls", true)!.GetMethod(args.Length > 2 ? args[2] : "Availability")!.Invoke(null, null);
    Console.WriteLine(JsonSerializer.Serialize(new { actor, actorHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), actorMvid = product.ManifestModule.ModuleVersionId, caller, callerHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(caller))), result }));
}
catch(Exception e) { Console.WriteLine(JsonSerializer.Serialize(Diagnostic(e))); Environment.ExitCode = 1; }
static object Diagnostic(Exception e) => new { type=e.GetType().AssemblyQualifiedName, message=e.Message,hresult=e.HResult, parameter=(e as ArgumentException)?.ParamName, stack=e.StackTrace, inner=e.InnerException is null ? null : Diagnostic(e.InnerException) };
sealed class ActorContext(string directory) : AssemblyLoadContext("VirtualizationCacheLengthReferenceConsumer", true)
{
    protected override Assembly? Load(AssemblyName name) { var candidate = Path.Combine(directory, name.Name + ".dll"); return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null; }
}
