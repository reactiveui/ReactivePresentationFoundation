using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace RPF.BuildTools;

public static partial class WindowsBaseMigrationGuard
{
    private const string WindowsBase = "WindowsBase";
    private const string PresentationPublicKey = "31bf3856ad364e35";
    private sealed record Identity(string Name, string Version, string Culture, string Token);
    private sealed record Export(int Row, string Name, string Namespace, string SimpleName, int Attributes,
        int TypeDefinitionId, string ImplementationKind, int ImplementationRow, int? ParentRow,
        string? ParentName, Identity Target);
    private sealed record Definition(int Row, string Name, int Attributes, int Visibility, int? ParentRow, string? ParentName);

    private sealed class Image : IDisposable
    {
        private readonly MemoryStream stream;
        private readonly PEReader pe;
        private readonly MetadataReader md;
        public Identity Identity { get; }
        public string Mvid => md.GetGuid(md.GetModuleDefinition().Mvid).ToString();
        public Image(byte[] bytes)
        {
            stream = new MemoryStream(bytes, writable: false);
            pe = new PEReader(stream);
            md = pe.GetMetadataReader();
            var definition = md.GetAssemblyDefinition();
            Identity = ReadIdentity(definition.Name, definition.Version, definition.Culture, definition.PublicKey, definition.Flags);
        }
        private Identity ReadIdentity(StringHandle name, Version version, StringHandle culture, BlobHandle key, AssemblyFlags flags)
        {
            byte[] bytes = md.GetBlobBytes(key);
            string token;
            if (bytes.Length == 0) token = "null";
            else if ((flags & AssemblyFlags.PublicKey) != 0)
            {
#pragma warning disable CA5350 // ECMA-335 public-key-token derivation requires SHA-1; this is not an integrity hash.
                byte[] digest = SHA1.HashData(bytes);
#pragma warning restore CA5350
                token = Convert.ToHexString(digest[^8..].Reverse().ToArray()).ToLowerInvariant();
            }
            else token = Convert.ToHexString(bytes).ToLowerInvariant();
            return new(md.GetString(name), version.ToString(), culture.IsNil ? string.Empty : md.GetString(culture), token);
        }
        private Identity ReadReference(AssemblyReferenceHandle handle)
        {
            var value = md.GetAssemblyReference(handle);
            return ReadIdentity(value.Name, value.Version, value.Culture, value.PublicKeyOrToken, value.Flags);
        }
        public Identity[] References() => md.AssemblyReferences.Select(ReadReference).ToArray();
        private string DefinitionName(TypeDefinitionHandle handle, HashSet<int> active)
        {
            int row = MetadataTokens.GetRowNumber(handle);
            if (!active.Add(row)) throw new InvalidDataException("TypeDef parent cycle.");
            var value = md.GetTypeDefinition(handle);
            var parent = value.GetDeclaringType();
            string name = md.GetString(value.Name), ns = md.GetString(value.Namespace);
            string result = parent.IsNil ? (ns.Length == 0 ? name : ns + "." + name) : DefinitionName(parent, active) + "+" + name;
            active.Remove(row);
            return result;
        }
        public Definition[] Definitions() => md.TypeDefinitions.Select(handle =>
        {
            var value = md.GetTypeDefinition(handle);
            var parent = value.GetDeclaringType();
            return new Definition(MetadataTokens.GetRowNumber(handle), DefinitionName(handle, []), (int)value.Attributes,
                (int)(value.Attributes & TypeAttributes.VisibilityMask), parent.IsNil ? null : MetadataTokens.GetRowNumber(parent),
                parent.IsNil ? null : DefinitionName(parent, []));
        }).ToArray();
        private (string Name, Identity Target) Route(ExportedTypeHandle handle, HashSet<int> active)
        {
            int row = MetadataTokens.GetRowNumber(handle);
            if (!active.Add(row)) throw new InvalidDataException("ExportedType parent cycle.");
            var value = md.GetExportedType(handle);
            string name = md.GetString(value.Name), ns = md.GetString(value.Namespace);
            Identity target;
            if (value.Implementation.Kind == HandleKind.ExportedType)
            {
                var parent = Route((ExportedTypeHandle)value.Implementation, active);
                name = parent.Name + "+" + name;
                target = parent.Target;
            }
            else if (value.Implementation.Kind == HandleKind.AssemblyReference)
            {
                name = ns.Length == 0 ? name : ns + "." + name;
                target = ReadReference((AssemblyReferenceHandle)value.Implementation);
            }
            else throw new InvalidDataException("Unsupported ExportedType implementation: " + value.Implementation.Kind);
            active.Remove(row);
            return (name, target);
        }
        public Export[] Exports() => md.ExportedTypes.Select(handle =>
        {
            var value = md.GetExportedType(handle);
            var route = Route(handle, []);
            bool nested = value.Implementation.Kind == HandleKind.ExportedType;
            return new Export(MetadataTokens.GetRowNumber(handle), route.Name, md.GetString(value.Namespace), md.GetString(value.Name),
                (int)value.Attributes, value.GetTypeDefinitionId(), value.Implementation.Kind.ToString(), MetadataTokens.GetRowNumber(value.Implementation),
                nested ? MetadataTokens.GetRowNumber(value.Implementation) : null,
                nested ? Route((ExportedTypeHandle)value.Implementation, []).Name : null, route.Target);
        }).ToArray();
        public ExternalRouteNode Node()
        {
            var definitions = Definitions();
            var exports = Exports();
            if (definitions.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != definitions.Length)
                throw new InvalidDataException("Ambiguous TypeDef.");
            if (exports.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != exports.Length)
                throw new InvalidDataException("Ambiguous ExportedType.");
            var byRow = definitions.ToDictionary(x => x.Row);
            bool Accessible(Definition value) => value.ParentRow is int parent
                ? value.Visibility is 2 or 4 or 7 && Accessible(byRow[parent]) : value.Visibility == 1;
            var node = new ExternalRouteNode(Identity, definitions.Select(x => x.Name).ToHashSet(StringComparer.Ordinal),
                definitions.Where(Accessible).Select(x => x.Name).ToHashSet(StringComparer.Ordinal),
                exports.ToDictionary(x => x.Name, x => x.Target, StringComparer.Ordinal));
            if (node.Definitions.Overlaps(node.Exports.Keys)) throw new InvalidDataException("Ambiguous definition/export.");
            return node;
        }
        public void Dispose() { pe.Dispose(); stream.Dispose(); }
    }
}
