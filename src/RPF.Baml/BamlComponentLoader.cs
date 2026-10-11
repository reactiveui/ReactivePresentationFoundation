// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml;

/// <summary>Loads the supported Microsoft SDK BAML component records.</summary>
public sealed class BamlComponentLoader : ICompiledComponentLoader
{
    /// <summary>Populates an existing generated component from its assembly resources.</summary>
    /// <param name="component">The generated component.</param>
    /// <param name="resourceLocator">The compiled component URI.</param>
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
    public void Load(object component, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(component);
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new BinaryReader(stream, new UTF8Encoding(false, true), true);
        new BamlDocumentReader(component, reader).Populate();
    }
}
