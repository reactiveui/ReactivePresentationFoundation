using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var runtime=Path.GetFullPath(args[0]);
var fixture=Path.GetFullPath(args[1]);
using var observation=new StringWriter();
var context=new RuntimeContext(runtime);
context.LoadFromAssemblyPath(Path.Combine(runtime,"WindowsBase.dll"));
var caller=context.LoadFromAssemblyPath(fixture).GetType("DependencyObjectNullableCalls.NullableCalls",true)!;
var result=(bool)caller.GetMethod("Observe")!.Invoke(null,null)!;
Console.WriteLine(JsonSerializer.Serialize(new {fixture,fixtureSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture))),runtime,observed=result},new JsonSerializerOptions {WriteIndented=true}));
return result?0:1;
internal sealed class RuntimeContext(string directory):AssemblyLoadContext("nullable-boundary",isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path=Path.Combine(directory,name.Name+".dll");
        return File.Exists(path)?LoadFromAssemblyPath(path):null;
    }
}
