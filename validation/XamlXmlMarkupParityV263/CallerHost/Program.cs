using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var actor = Path.GetFullPath(args[0]);
var caller = Path.GetFullPath(args[1]);
var closure = Path.GetFullPath(args.Length > 2 ? args[2] : Path.GetDirectoryName(actor)!);
var context = new ReferenceContext(actor, closure);
var product = context.LoadFromAssemblyPath(actor);
var consumer = context.LoadFromAssemblyPath(caller);
using var scope = context.EnterContextualReflection();
var result = consumer.GetType("XamlXmlMarkupReferenceCalls", true)!.GetMethod("Run")!.Invoke(null, null);
object Identity(Assembly a) => new { name=a.FullName,path=a.Location,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a.Location))).ToLowerInvariant(),mvid=a.ManifestModule.ModuleVersionId };
Console.WriteLine(JsonSerializer.Serialize(new { actor=Identity(product),caller=Identity(consumer),closure,result,loaded=context.Assemblies.Select(Identity).OrderBy(x=>JsonSerializer.Serialize(x)).ToArray() }));
sealed class ReferenceContext(string actor,string closure) : AssemblyLoadContext("XamlXmlMarkupReferenceV263",true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        if(name.Name=="System.Xaml") return LoadFromAssemblyPath(actor);
        // The official closure wins; framework dependencies absent from it use the host framework.
        var path=Path.Combine(closure,name.Name+".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
