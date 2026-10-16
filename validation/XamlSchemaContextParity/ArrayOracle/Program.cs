using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;
using System.Xaml.Schema;
public static class Program
{
 public static void Main(string[] args)
 {
  var rows=ContextArrayCases.Run();File.WriteAllText(args[0],JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));
  object Identity(Assembly a)=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a.Location)))};
  File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),"array-official-identity.json"),JsonSerializer.Serialize(new{canonicalVersion="10.0.13",runtimeVersion="10.0.12",runtime=Identity(typeof(XamlSchemaContext).Assembly),caller=Identity(typeof(Program).Assembly),caseCount=rows.Count,entrypoint="ContextArrayCases.Run",sourceControlQueries=false,sourceLink=false},new JsonSerializerOptions{WriteIndented=true}));
 }
}
