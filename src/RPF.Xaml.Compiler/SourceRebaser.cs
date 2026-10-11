// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Rewrites dictionary and startup page references to their logical resource paths while a page is read.</summary>
/// <param name="file">The physical page that contains the references.</param>
/// <param name="projectDirectory">The project source directory.</param>
/// <param name="assemblyName">The assembly identity used by component resource URIs.</param>
/// <param name="sources">The selected physical-to-logical path map.</param>
internal sealed class SourceRebaser(string file, string projectDirectory, string assemblyName, Dictionary<string, string> sources)
{
    /// <summary>The application root element name.</summary>
    private const string ApplicationElement = "Application";

    /// <summary>The dictionary element name.</summary>
    private const string DictionaryElement = "ResourceDictionary";

    /// <summary>The prefix that marks an application-absolute pack URI.</summary>
    private const string PackPrefix = "pack://application:,,,";

    /// <summary>Replaces a dictionary Source or application StartupUri value; other attributes are unchanged.</summary>
    /// <param name="element">The element being read.</param>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The attribute value as written.</param>
    /// <returns>The value the compiler should use.</returns>
    internal string Rewrite(XamlElement element, XamlName name, string value)
    {
        if (name.NamespaceName.Length != 0)
        {
            return value;
        }

        if (name.LocalName == "Source" && element.Name.LocalName == DictionaryElement)
        {
            return RebaseDictionary(value);
        }

        return name.LocalName == "StartupUri" && element.Parent is null && element.Name.LocalName == ApplicationElement
            ? RebaseStartup(value)
            : value;
    }

    /// <summary>Resolves a dictionary-relative source to an assembly component URI.</summary>
    /// <param name="value">The Source value as written.</param>
    /// <returns>The rebased Source value.</returns>
    private string RebaseDictionary(string value)
    {
        if (value.StartsWith(PackPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return value[PackPrefix.Length..];
        }

        if (value.StartsWith('/') || value.Contains(':', StringComparison.Ordinal))
        {
            return value;
        }

        var resolved = Resolve(value);
        var logical = sources.TryGetValue(resolved, out var mapped) ? mapped : Path.GetRelativePath(projectDirectory, resolved).Replace('\\', '/');
        return $"/{assemblyName};component/{logical}";
    }

    /// <summary>Maps a linked application's physical-relative startup page to its declared logical Link path.</summary>
    /// <param name="value">The StartupUri value as written.</param>
    /// <returns>The logical path when the page is selected; otherwise the original value.</returns>
    private string RebaseStartup(string value)
    {
        if (value.StartsWith('/') || value.Contains(':', StringComparison.Ordinal))
        {
            return value;
        }

        return sources.TryGetValue(Resolve(value), out var logical) ? logical : value;
    }

    /// <summary>Resolves a page-relative reference to an absolute physical path.</summary>
    /// <param name="value">The relative reference.</param>
    /// <returns>The absolute path.</returns>
    private string Resolve(string value)
    {
        var directory = Path.GetDirectoryName(file) ?? projectDirectory;
        return Path.GetFullPath(Path.Combine(directory, Uri.UnescapeDataString(value)));
    }
}
