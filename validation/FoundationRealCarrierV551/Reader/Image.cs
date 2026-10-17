// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace FoundationRealCarrier.Reader;

/// <summary>Reads physical PE metadata without loading or executing the assembly.</summary>
internal sealed class Image : IDisposable
{
    /// <summary>The ECMA-335 public key token length in bytes.</summary>
    private const int TokenLength = 8;

    /// <summary>The backing physical image stream.</summary>
    private readonly FileStream _stream;

    /// <summary>The portable executable reader.</summary>
    private readonly PEReader _pe;

    /// <summary>The raw metadata table reader.</summary>
    private readonly MetadataReader _metadata;

    /// <summary>Initializes a new instance of the <see cref="Image"/> class.</summary>
    /// <param name="path">The physical assembly path.</param>
    internal Image(string path)
    {
        Path = System.IO.Path.GetFullPath(path);
        _stream = File.OpenRead(Path);
        _pe = new(_stream);
        _metadata = _pe.GetMetadataReader();
        AssemblyDefinition definition = _metadata.GetAssemblyDefinition();
        Identity = ReadIdentity(definition.Name, definition.Version, definition.Culture, definition.PublicKey, definition.Flags);
    }

    /// <summary>Gets the full physical image path.</summary>
    internal string Path { get; }

    /// <summary>Gets the complete assembly definition identity.</summary>
    internal Identity Identity { get; }

    /// <summary>Reads all exported type rows, retaining physical row evidence.</summary>
    /// <returns>The raw rows and their resolved target identities.</returns>
    internal List<Export> Exports()
    {
        List<Export> exports = [];
        foreach (ExportedTypeHandle handle in _metadata.ExportedTypes)
        {
            exports.Add(ReadExport(handle));
        }

        return exports;
    }

    /// <summary>Reads all local type definitions and their parent evidence.</summary>
    /// <returns>The physical type definition rows.</returns>
    internal List<Definition> Definitions()
    {
        List<Definition> definitions = [];
        foreach (TypeDefinitionHandle handle in _metadata.TypeDefinitions)
        {
            TypeDefinition definition = _metadata.GetTypeDefinition(handle);
            TypeDefinitionHandle parent = definition.GetDeclaringType();
            definitions.Add(new(
                MetadataTokens.GetRowNumber(handle),
                TypeName(handle),
                (int)definition.Attributes,
                (int)(definition.Attributes & TypeAttributes.VisibilityMask),
                parent.IsNil ? null : MetadataTokens.GetRowNumber(parent),
                parent.IsNil ? null : TypeName(parent)));
        }

        return definitions;
    }

    /// <summary>Captures physical image identity, route, definition, and reference evidence.</summary>
    /// <param name="names">The reviewed route inventory.</param>
    /// <returns>A complete metadata evidence snapshot.</returns>
    internal object Snapshot(string[] names) => new
    {
        Path,
        Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path))).ToLowerInvariant(),
        Mvid = _metadata.GetGuid(_metadata.GetModuleDefinition().Mvid),
        Identity,
        DefinitionAssemblyFlags = (int)_metadata.GetAssemblyDefinition().Flags,
        DefinitionPublicKey = Convert.ToHexString(_metadata.GetBlobBytes(_metadata.GetAssemblyDefinition().PublicKey)).ToLowerInvariant(),
        Definitions = SelectedDefinitions(names),
        ExportedTypes = Exports(),
        AssemblyRefs = AssemblyReferences(),
    };

    /// <summary>Releases the metadata reader and its physical image stream.</summary>
    void IDisposable.Dispose()
    {
        _pe.Dispose();
        _stream.Dispose();
    }

    /// <summary>Normalizes an empty culture to its identity representation.</summary>
    /// <param name="value">The declared culture.</param>
    /// <returns>The normalized culture.</returns>
    private static string EmptyCulture(string value) => value.Length == 0 ? "neutral" : value;

    /// <summary>Derives the ECMA-335 public key token from a complete public key.</summary>
    /// <param name="bytes">The complete assembly public key.</param>
    /// <returns>The normalized public key token.</returns>
    [SuppressMessage(
        "Security",
        "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "ECMA-335 requires SHA-1 token derivation for metadata identity, not cryptographic security.")]
    private static string PublicKeyToken(byte[] bytes)
    {
        // ECMA-335 defines identity tokens using the reversed low eight digest bytes.
        byte[] hash = SHA1.HashData(bytes);
        byte[] token = new byte[TokenLength];
        for (int index = 0; index < TokenLength; index++)
        {
            token[index] = hash[hash.Length - index - 1];
        }

        return Convert.ToHexString(token).ToLowerInvariant();
    }

    /// <summary>Reads and normalizes a complete definition or reference identity.</summary>
    /// <param name="name">The assembly name handle.</param>
    /// <param name="version">The complete assembly version.</param>
    /// <param name="culture">The declared culture handle.</param>
    /// <param name="key">The public key or token blob handle.</param>
    /// <param name="flags">The raw identity flags.</param>
    /// <returns>The complete normalized identity.</returns>
    private Identity ReadIdentity(StringHandle name, Version version, StringHandle culture, BlobHandle key, AssemblyFlags flags)
    {
        byte[] bytes = _metadata.GetBlobBytes(key);
        string token = "null";
        if (bytes.Length != 0)
        {
            token = (flags & AssemblyFlags.PublicKey) != 0 ? PublicKeyToken(bytes) : Convert.ToHexString(bytes).ToLowerInvariant();
        }

        return new(
            _metadata.GetString(name),
            version.ToString(),
            culture.IsNil ? "neutral" : EmptyCulture(_metadata.GetString(culture)),
            token);
    }

    /// <summary>Reads a complete assembly reference identity.</summary>
    /// <param name="handle">The reference table handle.</param>
    /// <returns>The normalized reference identity.</returns>
    private Identity RefIdentity(AssemblyReferenceHandle handle)
    {
        AssemblyReference reference = _metadata.GetAssemblyReference(handle);
        return ReadIdentity(reference.Name, reference.Version, reference.Culture, reference.PublicKeyOrToken, reference.Flags);
    }

    /// <summary>Resolves the complete name of a local type definition.</summary>
    /// <param name="handle">The definition table handle.</param>
    /// <returns>The namespace-qualified and nesting-qualified name.</returns>
    private string TypeName(TypeDefinitionHandle handle)
    {
        TypeDefinition definition = _metadata.GetTypeDefinition(handle);
        string name = _metadata.GetString(definition.Name);
        TypeDefinitionHandle parent = definition.GetDeclaringType();
        if (!parent.IsNil)
        {
            return $"{TypeName(parent)}+{name}";
        }

        string typeNamespace = _metadata.GetString(definition.Namespace);
        return typeNamespace.Length == 0 ? name : $"{typeNamespace}.{name}";
    }

    /// <summary>Resolves a route through nested exported type parents.</summary>
    /// <param name="handle">The exported type table handle.</param>
    /// <param name="active">The active parent row numbers for cycle detection.</param>
    /// <returns>The complete route name and assembly target identity.</returns>
    private (string Name, Identity? Target) Route(ExportedTypeHandle handle, HashSet<int> active)
    {
        int row = MetadataTokens.GetRowNumber(handle);
        if (!active.Add(row))
        {
            throw new BadImageFormatException("ExportedType parent cycle");
        }

        ExportedType export = _metadata.GetExportedType(handle);
        string name = _metadata.GetString(export.Name);
        Identity? target;
        if (export.Implementation.Kind == HandleKind.ExportedType)
        {
            (string Name, Identity? Target) parent = Route((ExportedTypeHandle)export.Implementation, active);
            name = $"{parent.Name}+{name}";
            target = parent.Target;
        }
        else
        {
            string typeNamespace = _metadata.GetString(export.Namespace);
            if (typeNamespace.Length != 0)
            {
                name = $"{typeNamespace}.{name}";
            }

            target = export.Implementation.Kind == HandleKind.AssemblyReference ? RefIdentity((AssemblyReferenceHandle)export.Implementation) : null;
        }

        _ = active.Remove(row);
        return (name, target);
    }

    /// <summary>Reads an exported type row with all raw route fields.</summary>
    /// <param name="handle">The exported type table handle.</param>
    /// <returns>The raw row with resolved parent and owner identities.</returns>
    private Export ReadExport(ExportedTypeHandle handle)
    {
        ExportedType export = _metadata.GetExportedType(handle);
        (string Name, Identity? Target) route = Route(handle, []);
        bool nested = export.Implementation.Kind == HandleKind.ExportedType;
        return new(
            MetadataTokens.GetRowNumber(handle),
            route.Name,
            _metadata.GetString(export.Namespace),
            _metadata.GetString(export.Name),
            (int)export.Attributes,
            export.IsForwarder,
            export.GetTypeDefinitionId(),
            export.Implementation.Kind.ToString(),
            MetadataTokens.GetRowNumber(export.Implementation),
            nested ? MetadataTokens.GetRowNumber(export.Implementation) : null,
            nested ? Route((ExportedTypeHandle)export.Implementation, []).Name : null,
            route.Target);
    }

    /// <summary>Selects reviewed definitions and their nested descendants.</summary>
    /// <param name="names">The reviewed route inventory.</param>
    /// <returns>The matching physical definition rows.</returns>
    private List<Definition> SelectedDefinitions(string[] names)
    {
        List<Definition> selected = [];
        foreach (Definition definition in Definitions())
        {
            foreach (string name in names)
            {
                if (definition.Name == name || definition.Name.StartsWith($"{name}+", StringComparison.Ordinal))
                {
                    selected.Add(definition);
                    break;
                }
            }
        }

        return selected;
    }

    /// <summary>Captures raw assembly reference identity and blob evidence.</summary>
    /// <returns>The ordered physical assembly reference snapshots.</returns>
    private List<object> AssemblyReferences()
    {
        List<object> references = [];
        foreach (AssemblyReferenceHandle handle in _metadata.AssemblyReferences)
        {
            AssemblyReference reference = _metadata.GetAssemblyReference(handle);
            references.Add(new
            {
                Row = MetadataTokens.GetRowNumber(handle),
                Identity = RefIdentity(handle),
                RawFlags = (int)reference.Flags,
                RawPublicKeyOrToken = Convert.ToHexString(_metadata.GetBlobBytes(reference.PublicKeyOrToken)).ToLowerInvariant(),
                RawHashValue = Convert.ToHexString(_metadata.GetBlobBytes(reference.HashValue)).ToLowerInvariant(),
            });
        }

        return references;
    }
}
