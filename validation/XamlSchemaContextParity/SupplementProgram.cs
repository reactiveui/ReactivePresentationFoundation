using System.Text.Json;
using System.Reflection;
using System.Security.Cryptography;
try {
var rows=ContextSupplementCases.Run();
File.WriteAllText(args[0],JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));
object Identity(Assembly a)=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a.Location)))};
File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),"supplement-official-identity.json"),JsonSerializer.Serialize(new{canonicalVersion="10.0.13",runtimeVersion="10.0.12",runtime=Identity(typeof(System.Xaml.XamlSchemaContext).Assembly),caller=Identity(Assembly.GetExecutingAssembly()),caseCount=rows.Count,entrypoint="ContextSupplementCases.Run",sourceControlQueries=false,sourceLink=false},new JsonSerializerOptions{WriteIndented=true}));
}
catch(Exception e){File.WriteAllText(args[0],e.ToString());throw;}
