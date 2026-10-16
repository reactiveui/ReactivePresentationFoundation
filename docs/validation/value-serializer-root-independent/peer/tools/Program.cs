using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using var input=File.OpenRead(args[0]);using var pe=new PEReader(input);var reader=pe.GetMetadataReader();
string Name(TypeDefinitionHandle h){var t=reader.GetTypeDefinition(h);return t.GetDeclaringType().IsNil?reader.GetString(t.Namespace)+"."+reader.GetString(t.Name):Name(t.GetDeclaringType())+"+"+reader.GetString(t.Name);}
var rows=reader.TypeDefinitions.Where(h=>Name(h) is "System.Windows.Markup.ValueSerializer" or "System.Windows.Markup.IValueSerializerContext"||Name(h).StartsWith("System.Windows.Markup.ValueSerializer+",StringComparison.Ordinal)).Select(h=>new{name=Name(h),fields=reader.GetTypeDefinition(h).GetFields().Select(f=>reader.GetFieldDefinition(f)).Select(f=>new{name=reader.GetString(f.Name),flags=f.Attributes.ToString(),signature=Convert.ToHexStringLower(reader.GetBlobBytes(f.Signature))}).ToArray()}).ToArray();
var baseTypes=rows.Where(r=>r.name is "System.Windows.Markup.ValueSerializer" or "System.Windows.Markup.IValueSerializerContext").ToArray();
var passed=baseTypes.Length==2&&baseTypes.All(r=>r.fields.Length==0)&&rows.Length==4&&rows.Where(r=>!baseTypes.Contains(r)).All(r=>r.fields.Length==1);
Console.WriteLine(JsonSerializer.Serialize(new{passed,path=Path.GetFullPath(args[0]),sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[0]))),rows,scope="Own RPF PE fields only; base and interface zerofields, immutable stringsingleton and converteradapter onefield each; no Microsoft bodies or execution"},new JsonSerializerOptions{WriteIndented=true}));return passed?0:1;
