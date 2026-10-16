using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var callerPath=Path.GetFullPath(args[0]);var actorPath=Path.GetFullPath(args[1]);
var context=new CallerContext(Path.GetDirectoryName(callerPath)!,Path.GetDirectoryName(actorPath)!);
object outcome;
try {var caller=context.LoadFromAssemblyPath(callerPath);outcome=new {rows=JsonDocument.Parse((string)caller.GetType("GridDefinitionValidation.Genuine.Calls",true)!.GetMethod("Run")!.Invoke(null,null)!).RootElement};}
catch(Exception e){var chain=new List<object>();for(var failure=e;failure is not null;failure=failure.InnerException)chain.Add(new{type=failure.GetType().FullName,failure.Message});outcome=new{blocked=chain};}
Console.WriteLine(JsonSerializer.Serialize(new{callerPath,callerSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(callerPath))),actorPath,actorSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actorPath))),outcome},new JsonSerializerOptions{WriteIndented=true}));
sealed class CallerContext(string callerDirectory,string actorDirectory):AssemblyLoadContext("GridDefinitionCanonicalCaller",true)
{
    protected override Assembly? Load(AssemblyName name){foreach(var directory in new[]{actorDirectory,callerDirectory}){var candidate=Path.Combine(directory,name.Name+".dll");if(File.Exists(candidate)&&name.Name is not("System.Runtime" or "System.ComponentModel.TypeConverter"))return LoadFromAssemblyPath(candidate);}return null;}
}
