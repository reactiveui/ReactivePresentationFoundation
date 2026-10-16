using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 5) throw new ArgumentException("BEFORE_COMPILER AFTER_COMPILER BEFORE_GENERATED AFTER_GENERATED NEW_REPORT");
if (File.Exists(args[4])) throw new IOException("Report already exists.");
var compilerBefore = PublicSurface(args[0]);
var compilerAfter = PublicSurface(args[1]);
var before = Generated(args[2]);
var after = Generated(args[3]);
var report = new
{
    passed = compilerBefore.SequenceEqual(compilerAfter),
    compilerPublicSurfaceEqual = compilerBefore.SequenceEqual(compilerAfter),
    compilerPublicBefore = compilerBefore,
    compilerPublicAfter = compilerAfter,
    inputs = args.Take(4).Select(path => new { path = Path.GetFullPath(path), sha256 = Hash(path) }).ToArray(),
    generatedBefore = before,
    generatedAfter = after,
    scope = "Own compiler public metadata equality and own generated consumer method-body size/local/EH/field diagnostics; no Microsoft implementation bodies.",
};
File.WriteAllText(args[4], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
return report.passed ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static string[] PublicSurface(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var result = new List<string>();
    foreach (var handle in reader.TypeDefinitions)
    {
        var type = reader.GetTypeDefinition(handle);
        if ((type.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public) continue;
        var name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
        result.Add($"T|{name}|{type.Attributes}");
        foreach (var methodHandle in type.GetMethods())
        {
            var method = reader.GetMethodDefinition(methodHandle);
            var access = method.Attributes & MethodAttributes.MemberAccessMask;
            if (access is not (MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)) continue;
            var parameters = method.GetParameters().Select(h =>
            {
                var parameter = reader.GetParameter(h);
                return $"{parameter.SequenceNumber}:{reader.GetString(parameter.Name)}:{parameter.Attributes}";
            });
            var attributes = method.GetCustomAttributes().Select(h => reader.GetCustomAttribute(h))
                .Select(a => $"{a.Constructor.Kind}:{Convert.ToHexString(reader.GetBlobBytes(a.Value))}");
            result.Add($"M|{name}.{reader.GetString(method.Name)}|{method.Attributes}|{method.ImplAttributes}|" +
                $"{Convert.ToHexString(reader.GetBlobBytes(method.Signature))}|{string.Join(';', parameters)}|{string.Join(';', attributes)}");
        }
    }
    return result.Order(StringComparer.Ordinal).ToArray();
}
static object Generated(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var fields = new List<string>();
    var methods = new List<object>();
    foreach (var handle in reader.TypeDefinitions)
    {
        var type = reader.GetTypeDefinition(handle);
        var name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
        foreach (var fieldHandle in type.GetFields())
        {
            var field = reader.GetFieldDefinition(fieldHandle);
            fields.Add($"{name}.{reader.GetString(field.Name)}|{field.Attributes}|{Convert.ToHexString(reader.GetBlobBytes(field.Signature))}");
        }
        foreach (var methodHandle in type.GetMethods())
        {
            var method = reader.GetMethodDefinition(methodHandle);
            if (method.RelativeVirtualAddress == 0) continue;
            var body = pe.GetMethodBody(method.RelativeVirtualAddress);
            var localCount = 0;
            if (!body.LocalSignature.IsNil)
            {
                var signature = reader.GetStandaloneSignature(body.LocalSignature);
                var blob = reader.GetBlobReader(signature.Signature);
                if (blob.ReadByte() != 7) throw new InvalidDataException("Expected own local signature.");
                localCount = blob.ReadCompressedInteger();
            }
            methods.Add(new { name = name + "." + reader.GetString(method.Name), ilBytes = body.GetILBytes()?.Length ?? 0,
                localCount, exceptionRegions = body.ExceptionRegions.Length, body.MaxStack, body.LocalVariablesInitialized });
        }
    }
    return new { fields = fields.Order(StringComparer.Ordinal).ToArray(), methods };
}
