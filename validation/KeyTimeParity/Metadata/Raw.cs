using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Raw
{
    internal static int Run(string[] paths)
    {
        var rows = paths.Select(Read).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
    static object Read(string path)
    {
        using var pe = new PEReader(File.OpenRead(path));
        var r = pe.GetMetadataReader();
        var a = r.GetAssemblyDefinition();
        return new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), assembly = r.GetString(a.Name), version = a.Version.ToString(), culture = r.GetString(a.Culture), publicKey = Convert.ToHexStringLower(r.GetBlobBytes(a.PublicKey)), mvid = r.GetGuid(r.GetModuleDefinition().Mvid), assemblyAttributes = Attr(r, a.GetCustomAttributes()), moduleAttributes = Attr(r, r.GetModuleDefinition().GetCustomAttributes()), references = r.AssemblyReferences.Select(h => { var d = r.GetAssemblyReference(h); return new { name = r.GetString(d.Name), version = d.Version.ToString(), culture = r.GetString(d.Culture), keyOrToken = Convert.ToHexStringLower(r.GetBlobBytes(d.PublicKeyOrToken)), flags = d.Flags.ToString() }; }).ToArray(), types = r.TypeDefinitions.Select(h => (h, d: r.GetTypeDefinition(h))).Where(x => r.GetString(x.d.Name).Contains("KeyTime", StringComparison.Ordinal) && (x.d.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public).Select(x => new { name = Name(r,x.h), flags = x.d.Attributes.ToString(), attributes = Attr(r,x.d.GetCustomAttributes()), methods = x.d.GetMethods().Select(h => r.GetMethodDefinition(h)).Where(m => (m.Attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem).Select(m => new { name = r.GetString(m.Name), flags = m.Attributes.ToString(), signature = Convert.ToHexStringLower(r.GetBlobBytes(m.Signature)), attributes = Attr(r,m.GetCustomAttributes()), parameters = m.GetParameters().Select(h => { var p = r.GetParameter(h); return new { name = r.GetString(p.Name), sequence = p.SequenceNumber, flags = p.Attributes.ToString(), attributes = Attr(r,p.GetCustomAttributes()) }; }).ToArray() }).ToArray(), properties = x.d.GetProperties().Select(h => { var p = r.GetPropertyDefinition(h); return new { name = r.GetString(p.Name), signature = Convert.ToHexStringLower(r.GetBlobBytes(p.Signature)), attributes = Attr(r,p.GetCustomAttributes()) }; }).ToArray(), fields = x.d.GetFields().Select(h => r.GetFieldDefinition(h)).Where(f => (f.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public).Select(f => new { name = r.GetString(f.Name), flags = f.Attributes.ToString(), signature = Convert.ToHexStringLower(r.GetBlobBytes(f.Signature)), constant = f.GetDefaultValue().IsNil ? null : Convert.ToHexStringLower(r.GetBlobBytes(r.GetConstant(f.GetDefaultValue()).Value)), attributes = Attr(r,f.GetCustomAttributes()) }).ToArray() }).ToArray() };
    }
    static object[] Attr(MetadataReader r, CustomAttributeHandleCollection handles) => handles.Select(h => { var a = r.GetCustomAttribute(h); var owner = a.Constructor.Kind == HandleKind.MemberReference ? r.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent : r.GetMethodDefinition((MethodDefinitionHandle)a.Constructor).GetDeclaringType(); var signature = a.Constructor.Kind == HandleKind.MemberReference ? r.GetMemberReference((MemberReferenceHandle)a.Constructor).Signature : r.GetMethodDefinition((MethodDefinitionHandle)a.Constructor).Signature; return (object)new { type = Name(r,owner), constructorSignature = Convert.ToHexStringLower(r.GetBlobBytes(signature)), blob = Convert.ToHexStringLower(r.GetBlobBytes(a.Value)) }; }).ToArray();
    static string Name(MetadataReader r, EntityHandle h) => h.Kind switch { HandleKind.TypeReference => Reference(r,(TypeReferenceHandle)h), HandleKind.TypeDefinition => Definition(r,(TypeDefinitionHandle)h), _ => h.Kind.ToString() };
    static string Definition(MetadataReader r, TypeDefinitionHandle h) { var d = r.GetTypeDefinition(h); return r.GetString(d.Namespace) + "." + r.GetString(d.Name); }
    static string Reference(MetadataReader r, TypeReferenceHandle h) { var d = r.GetTypeReference(h); var scope = d.ResolutionScope.Kind == HandleKind.AssemblyReference ? r.GetAssemblyReference((AssemblyReferenceHandle)d.ResolutionScope) : default; return r.GetString(d.Namespace) + "." + r.GetString(d.Name) + (d.ResolutionScope.Kind == HandleKind.AssemblyReference ? ", " + r.GetString(scope.Name) + ", Version=" + scope.Version + ", Culture=" + r.GetString(scope.Culture) + ", KeyOrToken=" + Convert.ToHexStringLower(r.GetBlobBytes(scope.PublicKeyOrToken)) : ""); }
}
