using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 3) throw new ArgumentException("Supply own BEFORE and AFTER generated assemblies, then NEW JSON.", nameof(args));
var before = Inspect(args[0]);
var after = Inspect(args[1]);
using var output = new FileStream(args[2], FileMode.CreateNew);
JsonSerializer.Serialize(output, new { scope = "Own generated method IL byte lengths, local counts and exception-region counts; no Microsoft bodies or semantic IL-equivalence claim.", before, after },
    new JsonSerializerOptions { WriteIndented = true });
static object Inspect(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var metadata = pe.GetMetadataReader();
    var rows = new List<object>();
    foreach (var handle in metadata.TypeDefinitions)
    {
        var type = metadata.GetTypeDefinition(handle);
        var typeName = metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name);
        foreach (var methodHandle in type.GetMethods())
        {
            var method = metadata.GetMethodDefinition(methodHandle);
            var name = metadata.GetString(method.Name);
            if (!name.Contains("InitializeComponent", StringComparison.Ordinal) || method.RelativeVirtualAddress == 0) continue;
            var body = pe.GetMethodBody(method.RelativeVirtualAddress);
            var locals = 0;
            if (!body.LocalSignature.IsNil)
            {
                var signature = metadata.GetStandaloneSignature(body.LocalSignature);
                var reader = metadata.GetBlobReader(signature.Signature);
                _ = reader.ReadSignatureHeader();
                locals = reader.ReadCompressedInteger();
            }
            rows.Add(new { typeName, name, ilBytes = body.GetILBytes()?.Length ?? 0, locals, exceptionRegions = body.ExceptionRegions.Length });
        }
    }
    return new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows };
}
