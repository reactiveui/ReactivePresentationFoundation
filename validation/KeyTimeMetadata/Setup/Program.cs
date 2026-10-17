using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
const string root="validation/KeyTimeMetadata";
const string upstream="validation/XamlXmlWriterMetadata";
var options=new JsonSerializerOptions{WriteIndented=true};
Directory.CreateDirectory(root+"/profiles");Directory.CreateDirectory(root+"/records-v151/profiles");Directory.CreateDirectory(root+"/Verifier");
var inventory=new[]{new{type="System.Windows.Media.Animation.KeyTime",rows=20},new{type="System.Windows.Media.Animation.KeyTimeType",rows=5},new{type="System.Windows.KeyTimeConverter",rows=5}};
var scope=JsonSerializer.Serialize(new{profile="key-time",types=inventory,typeCount=3,rowCount=30,referenceVersion="10.0.13",status="Canonical metadata only; source and actual acceptance pending HOLD."},options)+"\n";
var scopeHash=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(scope)));
File.WriteAllText(root+"/profiles/key-time.scope.json",scope);File.WriteAllText(root+"/records-v151/profiles/key-time.scope.json",scope);
var source=File.ReadAllText(upstream+"/Program.cs").Replace("WriterScopeHash","KeyTimeScopeHash").Replace("32a7ae896993fbcaba1c42c0e0ca74dd7c2185a3211a2cbeb9f07453420eb427",scopeHash).Replace("xml-writer","key-time").Replace("XamlXmlWriterMetadata","KeyTimeMetadata").Replace("records-v116","records-v151").Replace("canonical-key-time-metadata-v116","canonical-key-time-metadata-v151").Replace("[(\"System.Xaml.XamlXmlWriter\", 19)]","[(\"System.Windows.Media.Animation.KeyTime\", 20), (\"System.Windows.Media.Animation.KeyTimeType\", 5), (\"System.Windows.KeyTimeConverter\", 5)]").Replace("\"System.Xaml.dll\"","\"PresentationCore.dll\"").Replace("scoped XML writer type","scoped KeyTime types");
source=source.Replace("            Validate(output);","            AddPublicLayout(output, reader, assembly);\n            Validate(output);");
var marker="    static void Validate(JsonNode document)";
var supplement="""
    static void AddPublicLayout(JsonNode document, MetadataReader reader, Assembly assembly)
    {
        foreach (var row in document["rows"]!.AsArray())
        {
            var type = assembly.GetType(row!["type"]!.GetValue<string>(), true)!;
            var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken));
            var layout = definition.GetLayout();
            row["publicLayout"] = Node(new { layout.IsDefault, layout.Size, layout.PackingSize });
            row["enumUnderlyingType"] = type.IsEnum ? TypeId(type.GetEnumUnderlyingType()) : null;
        }
    }
""";
source=source.Replace(marker,supplement+"\n"+marker);
File.WriteAllText(root+"/Program.cs",source);
File.WriteAllText(root+"/Metadata.csproj",File.ReadAllText(upstream+"/Metadata.csproj").Replace("Verifier/**/*.cs","Verifier/**/*.cs;Setup/**/*.cs"));
File.Copy(upstream+"/Verifier/Verifier.csproj",root+"/Verifier/Verifier.csproj",true);
var guards=new JsonObject();
foreach(var dir in new[]{"validation/XamlMetadata","validation/XamlPipelineMetadata","validation/XamlConcreteReaderMetadata",upstream,"validation/KeyTimeParity"})
if(Directory.Exists(dir)) foreach(var file in Directory.EnumerateFiles(dir,"*",SearchOption.AllDirectories).Where(p=>!p.Split('/').Any(s=>s is "bin" or "obj")))guards[file]=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
File.WriteAllText(root+"/records-v151/original-guard-before.json",guards.ToJsonString(options));
Console.WriteLine(scopeHash);
var inherited=JsonNode.Parse(File.ReadAllText(upstream+"/records-v116/original-guard-before.json"))!.AsObject();
foreach(var entry in inherited){var actual=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(entry.Key)));if(actual!=entry.Value!.GetValue<string>())throw new InvalidDataException("Historical guard failed: "+entry.Key);guards[entry.Key]=actual;}
File.WriteAllText(root+"/records-v151/original-guard-before.json",guards.ToJsonString(options));
