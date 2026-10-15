using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class FixtureInspector
{
    private static int Main(string[] args)
    {
        if (args[0] == "--run")
        {
            try
            {
                var method = typeof(NameCompatibilityFixture.KnownSignatureGaps).GetMethod(args[1], BindingFlags.Public | BindingFlags.Static)!;
                var result = method.Invoke(null, null);
                Console.WriteLine(JsonSerializer.Serialize(new { method = args[1], success = Equals(result, 31), result }));
                return Equals(result, 31) ? 0 : 1;
            }
            catch (Exception exception)
            {
                var failure = exception is TargetInvocationException { InnerException: not null } wrapped ? wrapped.InnerException! : exception;
                Console.WriteLine(JsonSerializer.Serialize(new { method = args[1], success = false, exceptionType = failure.GetType().FullName, failure.Message }));
                return 1;
            }
        }
        using var stream = File.OpenRead(args[0]);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var references = reader.TypeReferences.Select(h =>
        {
            var type = reader.GetTypeReference(h);
            var scope = type.ResolutionScope;
            while (scope.Kind == HandleKind.TypeReference) scope = reader.GetTypeReference((TypeReferenceHandle)scope).ResolutionScope;
            var assembly = scope.Kind == HandleKind.AssemblyReference ? reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)scope).Name) : "module";
            return new { fullName = TypeName(reader, h), assembly };
        }).ToArray();
        var members = reader.MemberReferences.Select(h =>
        {
            var member = reader.GetMemberReference(h);
            var parent = member.Parent.Kind == HandleKind.TypeReference ? TypeName(reader, (TypeReferenceHandle)member.Parent) : member.Parent.Kind.ToString();
            return new { name = reader.GetString(member.Name), parent, signatureBlobHex = Convert.ToHexString(reader.GetBlobBytes(member.Signature)) };
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(args[0]), typeReferences = references, memberReferences = members }, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
    private static string TypeName(MetadataReader reader, TypeReferenceHandle handle)
    {
        var value = reader.GetTypeReference(handle);
        return value.ResolutionScope.Kind == HandleKind.TypeReference ? TypeName(reader, (TypeReferenceHandle)value.ResolutionScope) + "+" + reader.GetString(value.Name) : (reader.GetString(value.Namespace) is var ns && ns.Length != 0 ? ns + "." : "") + reader.GetString(value.Name);
    }
}
