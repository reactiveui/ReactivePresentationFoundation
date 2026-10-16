using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var matching = reader.TypeDefinitions.Where(h => { var t = reader.GetTypeDefinition(h); return reader.GetString(t.Namespace) == "System.Xaml" && reader.GetString(t.Name) == "XamlNodeType"; }).ToArray();
if (matching.Length != 1) throw new InvalidOperationException($"Expected exactly one XamlNodeType, found {matching.Length}.");
var type = reader.GetTypeDefinition(matching[0]);
string TypeName(EntityHandle h) => h.Kind switch { HandleKind.TypeReference => reader.GetString(reader.GetTypeReference((TypeReferenceHandle)h).Namespace) + "." + reader.GetString(reader.GetTypeReference((TypeReferenceHandle)h).Name), HandleKind.TypeDefinition => reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)h).Namespace) + "." + reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)h).Name), _ => h.Kind.ToString() };
object[] Attributes(CustomAttributeHandleCollection handles) => handles.Select(h => { var a = reader.GetCustomAttribute(h); var constructor = a.Constructor; var parent = constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType(); return (object)new { type = TypeName(parent), blob = Convert.ToHexString(reader.GetBlobBytes(a.Value)) }; }).ToArray();
int ReadConstant(ConstantHandle h) { var c = reader.GetConstant(h); var b = reader.GetBlobReader(c.Value); return c.TypeCode switch { ConstantTypeCode.Byte => b.ReadByte(), ConstantTypeCode.Int16 => b.ReadInt16(), ConstantTypeCode.Int32 => b.ReadInt32(), _ => throw new InvalidOperationException(c.TypeCode.ToString()) }; }
string FieldType(BlobHandle h) { var b = reader.GetBlobReader(h); _ = b.ReadSignatureHeader(); var code = b.ReadSignatureTypeCode(); return code == SignatureTypeCode.TypeHandle ? TypeName(b.ReadTypeHandle()) : code.ToString(); }
var fields = type.GetFields().Select(h => { var f = reader.GetFieldDefinition(h); var c = f.GetDefaultValue(); return new { name = reader.GetString(f.Name), flags = f.Attributes.ToString(), signature = FieldType(f.Signature), value = c.IsNil ? (int?)null : ReadConstant(c), attributes = Attributes(f.GetCustomAttributes()) }; }).ToArray();
var result = new { name = "System.Xaml.XamlNodeType", flags = type.Attributes.ToString(), baseType = TypeName(type.BaseType), attributes = Attributes(type.GetCustomAttributes()), fields, declaredMethods = type.GetMethods().Count, declaredProperties = type.GetProperties().Count, declaredEvents = type.GetEvents().Count, declaredInterfaces = type.GetInterfaceImplementations().Count };
Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
