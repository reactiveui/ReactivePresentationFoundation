using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var callerPath = Path.GetFullPath(args[0]);
var actorPath = Path.GetFullPath(args[1]);
var context = new CallerContext(Path.GetDirectoryName(callerPath)!, Path.GetDirectoryName(actorPath)!);
var caller = context.LoadFromAssemblyPath(callerPath);
var method = caller.GetType("FontWeightValueParity.Genuine.Calls", true)!.GetMethod("Run")!;
var rows = JsonDocument.Parse((string)method.Invoke(null, null)!).RootElement;
Console.WriteLine(JsonSerializer.Serialize(new { callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(callerPath))), actorSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actorPath))), rows },new JsonSerializerOptions {WriteIndented=true}));
sealed class CallerContext(string callerDirectory, string actorDirectory) : AssemblyLoadContext("GridLengthReferenceCaller",true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        foreach (var directory in new[]{actorDirectory,callerDirectory})
        {
            var candidate = Path.Combine(directory,name.Name+".dll");
            if (File.Exists(candidate) && name.Name is not ("System.Runtime" or "System.ComponentModel.TypeConverter")) return LoadFromAssemblyPath(candidate);
        }
        return null;
    }
}
