using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var directory=Path.GetFullPath(args[0]);
var fixture=Path.GetFullPath(args[1]);
var context=new RuntimeContext(directory);
context.LoadFromAssemblyPath(Path.Combine(directory,"WindowsBase.dll"));
int? result=null;string? error=null;
try { result=(int)context.LoadFromAssemblyPath(fixture).GetType("DependencyObjectNonvirtualFixture.Probe",true)!.GetMethod("Run")!.Invoke(null,null)!; }
catch(Exception exception) { var actual=exception is TargetInvocationException invocation?invocation.InnerException??exception:exception;error=actual.ToString(); }
Console.WriteLine(JsonSerializer.Serialize(new{directory,fixture,sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture))),result,error},new JsonSerializerOptions{WriteIndented=true}));
return result==31&&error is null?0:1;
internal sealed class RuntimeContext(string directory):AssemblyLoadContext("nonvirtual-read-only-probe",true)
{
 protected override Assembly? Load(AssemblyName name) { var path=Path.Combine(directory,name.Name+".dll");return File.Exists(path)?LoadFromAssemblyPath(path):null; }
}
