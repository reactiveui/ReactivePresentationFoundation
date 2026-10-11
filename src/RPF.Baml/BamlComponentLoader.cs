// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Baml;

/// <summary>Loads the supported Microsoft SDK BAML component records.</summary>
public sealed class BamlComponentLoader : ICompiledComponentLoader, ICompiledRootLoader
{
    /// <summary>The reason BAML loading is not trim safe.</summary>
    private const string Reflection = "BAML records name types, members and converters by string, so the application must keep what the markup uses.";

    /// <summary>Creates the root of a compiled resource and fills it from the resource.</summary>
    /// <param name="stream">The compiled markup stream, which is not closed.</param>
    /// <param name="baseUri">The URI of the resource, which becomes the base URI of the root.</param>
    /// <param name="resourceAssembly">The assembly that holds the resource, in which the types of local namespaces are looked up.</param>
    /// <returns>The root.</returns>
    /// <remarks>
    /// The type of the root, and every type that the markup names, must be available to the application.
    /// A Native AOT application keeps them with the usual trimming roots, as it does for any activated type.
    /// </remarks>
    [RequiresUnreferencedCode(Reflection)]
    public object LoadRoot(Stream stream, Uri baseUri, System.Reflection.Assembly? resourceAssembly)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(baseUri);
        if (stream.CanSeek)
        {
            return LoadSeekableRoot(stream, baseUri, resourceAssembly);
        }

        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        copy.Position = 0;
        return LoadSeekableRoot(copy, baseUri, resourceAssembly);
    }

    /// <summary>Populates an existing generated component from its assembly resources.</summary>
    /// <param name="component">The generated component.</param>
    /// <param name="resourceLocator">The compiled component URI.</param>
    [RequiresUnreferencedCode(Reflection)]
    public void LoadComponent(object component, Uri resourceLocator)
    {
        ArgumentNullException.ThrowIfNull(component);
        ArgumentNullException.ThrowIfNull(resourceLocator);
        var path = resourceLocator.OriginalString;
        var separator = path.IndexOf(";component/", StringComparison.OrdinalIgnoreCase);
        path = separator >= 0 ? path[(separator + ";component/".Length)..] : path.TrimStart('/');
        path = Path.ChangeExtension(path, ".baml").ToLowerInvariant();
        var assembly = component.GetType().Assembly;
        foreach (var resource in assembly.GetManifestResourceNames())
        {
            if (!resource.EndsWith(".g.resources", StringComparison.Ordinal))
            {
                continue;
            }

            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var resources = new ResourceReader(stream);
            foreach (DictionaryEntry entry in resources)
            {
                if (entry.Key is string key && string.Equals(key, path, StringComparison.OrdinalIgnoreCase) && entry.Value is Stream baml)
                {
                    Load(component, baml);
                    return;
                }
            }
        }

        throw new FileNotFoundException($"Compiled component '{path}' was not found in '{assembly.GetName().Name}'.");
    }

    /// <summary>Populates an existing root from a bounded BAML stream.</summary>
    /// <param name="component">The existing root.</param>
    /// <param name="stream">The compiled markup stream.</param>
    [RequiresUnreferencedCode(Reflection)]
    public void Load(object component, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(component);
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new BinaryReader(stream, new UTF8Encoding(false, true), true);
        new BamlDocumentReader(component, reader).Populate();
    }

    /// <summary>Creates and fills the root from a stream that can be read twice.</summary>
    /// <param name="source">The compiled markup stream.</param>
    /// <param name="baseUri">The URI of the resource.</param>
    /// <param name="resourceAssembly">The assembly that holds the resource.</param>
    /// <returns>The root.</returns>
    [RequiresUnreferencedCode(Reflection)]
    private static object LoadSeekableRoot(Stream source, Uri baseUri, System.Reflection.Assembly? resourceAssembly)
    {
        var start = source.Position;
        using var probe = new BinaryReader(source, new UTF8Encoding(false, true), true);
        var rootType = BamlDocumentReader.ForRootDiscovery(probe, resourceAssembly).ReadRootType();
        var root = Activator.CreateInstance(rootType) ?? throw new InvalidDataException($"Cannot create BAML type {rootType.FullName}.");
        source.Position = start;
        if (root is IUriContext context)
        {
            context.BaseUri = baseUri;
        }

        using var reader = new BinaryReader(source, new UTF8Encoding(false, true), true);
        BamlDocumentReader.ForCreatedRoot(root, reader, resourceAssembly).Populate();
        return root;
    }
}
