using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
var bytes = File.ReadAllBytes(args[0]);
using var pe = new PEReader(new MemoryStream(bytes, writable: false));
var md = pe.GetMetadataReader();
var header = pe.PEHeaders.CorHeader ?? throw new InvalidDataException("Managed header missing.");
var entry = md.GetMethodDefinition((MethodDefinitionHandle)MetadataTokens.Handle(header.EntryPointTokenOrRelativeVirtualAddress));
var attributes = entry.GetCustomAttributes().Select(h =>
{
    var a = md.GetCustomAttribute(h);
    if (a.Constructor.Kind != HandleKind.MemberReference) throw new InvalidDataException("Unexpected attribute constructor.");
    var member = md.GetMemberReference((MemberReferenceHandle)a.Constructor);
    var type = md.GetTypeReference((TypeReferenceHandle)member.Parent);
    return md.GetString(type.Namespace) + "." + md.GetString(type.Name);
}).ToArray();
bool passed = md.GetString(entry.Name) == "Main" && attributes.Contains("System.STAThreadAttribute", StringComparer.Ordinal);
Console.WriteLine(JsonSerializer.Serialize(new { passed, source = Path.GetFullPath(args[0]), sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)), entryPoint = md.GetString(entry.Name), attributes, scope = "Static PE entrypoint inspection only; no Oracle assembly or Windows runtime code executed." }));
return passed ? 0 : 1;
