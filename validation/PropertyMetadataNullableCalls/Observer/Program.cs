using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var runtime=Path.GetFullPath(args[0]);
var fixture=Path.GetFullPath(args[1]);
var context=new RuntimeContext(runtime);
context.LoadFromAssemblyPath(Path.Combine(runtime,"WindowsBase.dll"));
var caller=context.LoadFromAssemblyPath(fixture).GetType("DependencyMetadataFixture.MetadataCalls",true)!;
var ownerType=context.LoadFromAssemblyPath(Path.Combine(runtime,"RPF.WindowsBase.dll")).GetType("System.Windows.DependencyObject",true)!;
var owner=Activator.CreateInstance(ownerType)!;
var observations=new List<object>();
var valid=true;
foreach(var prefix in new[]{"Base","Ui","Framework"})
{
    var defaultValue=caller.GetMethod(prefix+"Default")!.Invoke(null,null);
    var changed=(Delegate)caller.GetMethod(prefix+"Changed")!.Invoke(null,null)!;
    var coerce=(Delegate)caller.GetMethod(prefix+"Coerce")!.Invoke(null,null)!;
    var coerced=coerce.DynamicInvoke(owner,17);
    var correct=Equals(defaultValue,17)&&changed.Method.Name=="OnChanged"&&coerce.Method.Name=="Coerce"&&Equals(coerced,17);
    valid&=correct;
    observations.Add(new{family=prefix,defaultValue,changedMethod=changed.Method.Name,coerceMethod=coerce.Method.Name,coerced,correct});
}
Console.WriteLine(JsonSerializer.Serialize(new{fixture,fixtureSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture))),runtime,observations,valid},new JsonSerializerOptions{WriteIndented=true}));
return valid?0:1;
internal sealed class RuntimeContext(string directory):AssemblyLoadContext("metadata-nullable-boundary",isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path=Path.Combine(directory,name.Name+".dll");
        return File.Exists(path)?LoadFromAssemblyPath(path):null;
    }
}
