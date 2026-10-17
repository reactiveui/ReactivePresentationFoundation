using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
using var pe = new PEReader(File.OpenRead(path));
var r = pe.GetMetadataReader();
var dataFormats = r.TypeDefinitions.Select(r.GetTypeDefinition).Single(t => r.GetString(t.Namespace) == "System.Windows" && r.GetString(t.Name) == "DataFormats");
var field = dataFormats.GetFields().Select(r.GetFieldDefinition).Single(f => r.GetString(f.Name) == "CommaSeparatedValue");
var signature = r.GetBlobReader(field.Signature);
var header = signature.ReadSignatureHeader();
var code = signature.ReadSignatureTypeCode();
var pass = r.GetString(r.GetAssemblyDefinition().Name) == "PresentationCore"
    && field.Attributes == (FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.InitOnly)
    && header.Kind == SignatureKind.Field && code == SignatureTypeCode.String && signature.RemainingBytes == 0
    && field.GetDefaultValue().IsNil && field.GetCustomAttributes().Count == 0;
var enumType = r.TypeDefinitions.Select(r.GetTypeDefinition).Single(t => r.GetString(t.Namespace) == "System.Windows" && r.GetString(t.Name) == "TextDataFormat");
var enumFields = enumType.GetFields().Select(r.GetFieldDefinition).Where(f => (f.Attributes & FieldAttributes.Literal) != 0).Select(f => new
{
    name = r.GetString(f.Name),
    value = r.GetBlobReader(r.GetConstant(f.GetDefaultValue()).Value).ReadInt32(),
}).ToArray();
pass &= enumFields.Select(f => $"{f.name}={f.value}").SequenceEqual(new[] { "Text=0", "UnicodeText=1", "Rtf=2", "Html=3", "CommaSeparatedValue=4", "Xaml=5" });
Console.WriteLine(JsonSerializer.Serialize(new { pass, path, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), physicalOwner = r.GetString(r.GetAssemblyDefinition().Name), field = new { name = "System.Windows.DataFormats.CommaSeparatedValue", attributes = field.Attributes.ToString(), type = code.ToString(), hasDefault = !field.GetDefaultValue().IsNil, customAttributeCount = field.GetCustomAttributes().Count }, enumFields }, new JsonSerializerOptions { WriteIndented = true }));
Environment.ExitCode = pass ? 0 : 1;
