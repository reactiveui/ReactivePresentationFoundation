using System.Text.Json;
using System.Reflection;
using System.Security.Cryptography;
string output=args.Length == 0 ? "observations.json" : args[0];
var rows=ContextParityCases.Run();
File.WriteAllText(output,JsonSerializer.Serialize(rows,new JsonSerializerOptions {WriteIndented=true}));
object Identity(Assembly a)=>new{path=a.Location,mvid=a.ManifestModule.ModuleVersionId,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a.Location)))};
File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)),"official-identity.json"),JsonSerializer.Serialize(new{canonicalVersion="10.0.13",runtimeVersion="10.0.12",runtime=Identity(typeof(System.Xaml.XamlSchemaContext).Assembly),caller=Identity(Assembly.GetExecutingAssembly()),caseCount=rows.Count,entrypoint="ContextParityCases.Run",sourceControlQueries=false,sourceLink=false},new JsonSerializerOptions{WriteIndented=true}));
