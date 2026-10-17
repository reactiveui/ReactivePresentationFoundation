using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

// Reads public PE metadata tables only. Never loads or invokes any inspected assembly.
if (args.Length is < 4 or > 5)
{
    Console.Error.WriteLine("usage: Reader canonical-WindowsBase.dll carrier.dll compiler-Packaging.dll runtime-Packaging.dll [Permissions.dll]");
    return 2;
}

string[] names = [
    "System.IO.Packaging.Package", "System.IO.Packaging.Package+PartOperation",
    "System.IO.Packaging.PackUriHelper", "System.IO.Packaging.PackUriHelper+ValidatedPartUri"];
using var canonical = new Image(args[0]);
using var carrier = new Image(args[1]);
using var reference = new Image(args[2]);
using var runtime = new Image(args[3]);
using var permissions = args.Length == 5 ? new Image(args[4]) : null;
var failures = new List<string>();
var canonicalRows = canonical.Exports();
var carrierRows = carrier.Exports();
if (canonical.Identity != new Identity("WindowsBase", "10.0.0.0", "neutral", "31bf3856ad364e35"))
    failures.Add("Canonical input does not have the required WindowsBase identity.");
if (carrier.Identity.Name != "RPF.Validation.PackagingForwardProbe")
    failures.Add("Carrier has the wrong noncanonical assembly name.");
if (carrierRows.Count != names.Length)
    failures.Add($"Expected exactly four bounded carrier exports; observed {carrierRows.Count}.");
foreach (string name in names)
{
    var expectedRows = canonicalRows.Where(e => e.Name == name).ToArray();
    var actualRows = carrierRows.Where(e => e.Name == name).ToArray();
    if (expectedRows.Length != 1 || actualRows.Length != 1)
    {
        failures.Add($"{name}: canonical/actual row multiplicity {expectedRows.Length}/{actualRows.Length}.");
        continue;
    }

    Export expected = expectedRows[0], actual = actualRows[0];
    if (expected.Attributes != (name.Contains('+') ? 0 : 0x00200000) ||
        expected.Target != new Identity("System.IO.Packaging", "10.0.0.0", "neutral", "b03f5f7f11d50a3a"))
        failures.Add($"{name}: canonical row does not match the retained fixed-v10 target contract.");
    // Row numbers differ between images; compare exact linked parent names while
    // retaining both original handles, raw attributes, namespace and TypeDefId.
    if (expected.Attributes != actual.Attributes || expected.Namespace != actual.Namespace ||
        expected.SimpleName != actual.SimpleName || expected.ImplementationKind != actual.ImplementationKind ||
        expected.ParentName != actual.ParentName || expected.TypeDefinitionId != actual.TypeDefinitionId ||
        expected.Target != actual.Target)
        failures.Add($"{name}: raw export shape or exact target identity differs.");
    foreach (var input in new[] { reference, runtime })
    {
        var definitions = input.Definitions().Where(d => d.Name == name).ToArray();
        if (definitions.Length != 1)
        {
            failures.Add($"{input.Path}: {name}: expected one direct TypeDef, got {definitions.Length}.");
            continue;
        }
        int expectedVisibility = name.Contains('+') ? (int)TypeAttributes.NestedAssembly : (int)TypeAttributes.Public;
        if (definitions[0].Visibility != expectedVisibility)
            failures.Add($"{input.Path}: {name}: expected raw visibility {expectedVisibility}, got {definitions[0].Visibility}.");
        if (input.Identity != actual.Target)
            failures.Add($"{input.Path}: {name}: physical owner differs from actual raw export target.");
    }
    if (carrier.Definitions().Any(d => d.Name == name))
        failures.Add($"{name}: carrier defines a forwarded type locally.");
}

Console.WriteLine(JsonSerializer.Serialize(new
{
    Schema = "rpf.validation.packaging-nested-forwarder.v406",
    MigrationReceipt = false,
    Scope = "Two public outer forwards and their two canonical internal nested rows only",
    Pass = failures.Count == 0,
    Failures = failures,
    Canonical = canonical.Snapshot(names),
    Carrier = carrier.Snapshot(names),
    CompilerReference = reference.Snapshot(names),
    Runtime = runtime.Snapshot(names),
    PermissionsObservation = permissions?.Snapshot([
        "System.Security.Permissions.MediaPermission", "System.Security.Permissions.MediaPermissionAttribute",
        "System.Security.Permissions.MediaPermissionAudio", "System.Security.Permissions.MediaPermissionImage",
        "System.Security.Permissions.MediaPermissionVideo", "System.Security.Permissions.WebBrowserPermission",
        "System.Security.Permissions.WebBrowserPermissionAttribute", "System.Security.Permissions.WebBrowserPermissionLevel"])
}, new JsonSerializerOptions { WriteIndented = true }));
return failures.Count == 0 ? 0 : 1;

sealed record Identity(string Name, string Version, string Culture, string PublicKeyToken);
sealed record Export(int Row, string Name, string Namespace, string SimpleName, int Attributes,
    bool IsForwarder, int TypeDefinitionId, string ImplementationKind, int ImplementationRow,
    int? ParentRow, string? ParentName, Identity? Target);
sealed record Definition(int Row, string Name, int Attributes, int Visibility, int? ParentRow, string? ParentName);

sealed class Image : IDisposable
{
    private readonly FileStream stream;
    private readonly PEReader pe;
    private readonly MetadataReader md;
    public string Path { get; }
    public Identity Identity { get; }

    public Image(string path)
    {
        Path = System.IO.Path.GetFullPath(path);
        stream = File.OpenRead(Path);
        pe = new PEReader(stream);
        md = pe.GetMetadataReader();
        var d = md.GetAssemblyDefinition();
        Identity = ReadIdentity(d.Name, d.Version, d.Culture, d.PublicKey, d.Flags);
    }

    private Identity ReadIdentity(StringHandle name, Version version, StringHandle culture, BlobHandle key, AssemblyFlags flags)
    {
        byte[] bytes = md.GetBlobBytes(key);
        string token;
        if (bytes.Length == 0) token = "null";
        else if ((flags & AssemblyFlags.PublicKey) != 0)
        {
            // ECMA-335 public-key tokens are defined as the low eight bytes of
            // the reversed SHA-1 digest. This hash derives an identity token;
            // it is not used to protect data or authenticate a signature.
#pragma warning disable CA5350 // ECMA-335 requires SHA-1 for public-key-token derivation.
            byte[] hash = SHA1.HashData(bytes);
#pragma warning restore CA5350
            token = Convert.ToHexString(hash[^8..].Reverse().ToArray()).ToLowerInvariant();
        }
        else token = Convert.ToHexString(bytes).ToLowerInvariant();
        return new(md.GetString(name), version.ToString(), culture.IsNil ? "neutral" : EmptyCulture(md.GetString(culture)), token);
    }

    private static string EmptyCulture(string value) => value.Length == 0 ? "neutral" : value;
    private Identity RefIdentity(AssemblyReferenceHandle handle)
    {
        var r = md.GetAssemblyReference(handle);
        return ReadIdentity(r.Name, r.Version, r.Culture, r.PublicKeyOrToken, r.Flags);
    }

    private string TypeName(TypeDefinitionHandle handle)
    {
        var t = md.GetTypeDefinition(handle);
        string name = md.GetString(t.Name);
        var parent = t.GetDeclaringType();
        if (!parent.IsNil) return TypeName(parent) + "+" + name;
        string ns = md.GetString(t.Namespace);
        return ns.Length == 0 ? name : ns + "." + name;
    }

    private (string Name, Identity? Target) Route(ExportedTypeHandle handle, HashSet<int> active)
    {
        if (!active.Add(MetadataTokens.GetRowNumber(handle))) throw new BadImageFormatException("ExportedType parent cycle");
        var t = md.GetExportedType(handle);
        string name = md.GetString(t.Name);
        Identity? target;
        if (t.Implementation.Kind == HandleKind.ExportedType)
        {
            var parent = Route((ExportedTypeHandle)t.Implementation, active);
            name = parent.Name + "+" + name;
            target = parent.Target;
        }
        else
        {
            string ns = md.GetString(t.Namespace);
            if (ns.Length != 0) name = ns + "." + name;
            target = t.Implementation.Kind == HandleKind.AssemblyReference ? RefIdentity((AssemblyReferenceHandle)t.Implementation) : null;
        }
        active.Remove(MetadataTokens.GetRowNumber(handle));
        return (name, target);
    }

    public List<Export> Exports() => md.ExportedTypes.Select(handle =>
    {
        var t = md.GetExportedType(handle);
        var route = Route(handle, []);
        bool nested = t.Implementation.Kind == HandleKind.ExportedType;
        return new Export(MetadataTokens.GetRowNumber(handle), route.Name, md.GetString(t.Namespace), md.GetString(t.Name),
            (int)t.Attributes, t.IsForwarder, t.GetTypeDefinitionId(), t.Implementation.Kind.ToString(),
            MetadataTokens.GetRowNumber(t.Implementation), nested ? MetadataTokens.GetRowNumber(t.Implementation) : null,
            nested ? Route((ExportedTypeHandle)t.Implementation, []).Name : null, route.Target);
    }).ToList();

    public List<Definition> Definitions() => md.TypeDefinitions.Select(handle =>
    {
        var t = md.GetTypeDefinition(handle);
        var parent = t.GetDeclaringType();
        return new Definition(MetadataTokens.GetRowNumber(handle), TypeName(handle), (int)t.Attributes,
            (int)(t.Attributes & TypeAttributes.VisibilityMask), parent.IsNil ? null : MetadataTokens.GetRowNumber(parent),
            parent.IsNil ? null : TypeName(parent));
    }).ToList();

    public object Snapshot(string[] names) => new
    {
        Path,
        Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path))).ToLowerInvariant(),
        Mvid = md.GetGuid(md.GetModuleDefinition().Mvid),
        Identity,
        DefinitionAssemblyFlags = (int)md.GetAssemblyDefinition().Flags,
        DefinitionPublicKey = Convert.ToHexString(md.GetBlobBytes(md.GetAssemblyDefinition().PublicKey)).ToLowerInvariant(),
        Definitions = Definitions().Where(d => names.Any(n => d.Name == n || d.Name.StartsWith(n + "+", StringComparison.Ordinal))),
        ExportedTypes = Exports(),
        AssemblyRefs = md.AssemblyReferences.Select(handle =>
        {
            var r = md.GetAssemblyReference(handle);
            return new
            {
                Row = MetadataTokens.GetRowNumber(handle),
                Identity = RefIdentity(handle),
                RawFlags = (int)r.Flags,
                RawPublicKeyOrToken = Convert.ToHexString(md.GetBlobBytes(r.PublicKeyOrToken)).ToLowerInvariant(),
                RawHashValue = Convert.ToHexString(md.GetBlobBytes(r.HashValue)).ToLowerInvariant()
            };
        }).ToArray()
    };

    public void Dispose() { pe.Dispose(); stream.Dispose(); }
}
