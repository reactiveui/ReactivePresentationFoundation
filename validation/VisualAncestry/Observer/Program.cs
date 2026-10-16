using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var directory=Path.GetFullPath(args[0]);
var fixture=Path.GetFullPath(args[1]);
var method=args[2];
var context=new RuntimeContext(directory);
context.LoadFromAssemblyPath(Path.Combine(directory,"WindowsBase.dll"));
bool? valid=null;string? errorType=null;string? errorMessage=null;
try
{
    var caller=context.LoadFromAssemblyPath(fixture).GetType("VisualDeclaredFixture.Caller",true)!;
    valid=(bool)caller.GetMethod(method)!.Invoke(null,null)!;
}
catch(Exception exception)
{
    var actual=exception is TargetInvocationException invocation?invocation.InnerException??exception:exception;
    errorType=actual.GetType().FullName;errorMessage=actual.Message;
}
Console.WriteLine(JsonSerializer.Serialize(new{fixture,fixtureSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture))),directory,method,valid,errorType,errorMessage},new JsonSerializerOptions{WriteIndented=true}));
return valid==true?0:1;
internal sealed class RuntimeContext(string directory):AssemblyLoadContext("visual-declared-plan",isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path=Path.Combine(directory,name.Name+".dll");
        return File.Exists(path)?LoadFromAssemblyPath(path):null;
    }
}
