// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Specifies settings for a XAML schema context.</summary>
public class XamlSchemaContextSettings
{
    /// <summary>The assembly name qualification setting.</summary>
    private bool _fullyQualifyAssemblyNamesInClrNamespaces;

    /// <summary>The duplicate markup extension arity setting.</summary>
    private bool _supportMarkupExtensionsWithDuplicateArity;

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaContextSettings"/> class.</summary>
    public XamlSchemaContextSettings()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaContextSettings"/> class using existing settings.</summary>
    /// <param name="settings">The settings to copy, or null to use default settings.</param>
    public XamlSchemaContextSettings(XamlSchemaContextSettings settings)
    {
        if (settings is null)
        {
            return;
        }

        _fullyQualifyAssemblyNamesInClrNamespaces = settings.FullyQualifyAssemblyNamesInClrNamespaces;
        _supportMarkupExtensionsWithDuplicateArity = settings.SupportMarkupExtensionsWithDuplicateArity;
    }

    /// <summary>Gets or sets a value indicating whether CLR namespace assembly names are fully qualified.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool FullyQualifyAssemblyNamesInClrNamespaces
    {
        get => _fullyQualifyAssemblyNamesInClrNamespaces;
        set => _fullyQualifyAssemblyNamesInClrNamespaces = value;
    }

    /// <summary>Gets or sets a value indicating whether markup extensions with duplicate constructor arities are supported.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool SupportMarkupExtensionsWithDuplicateArity
    {
        get => _supportMarkupExtensionsWithDuplicateArity;
        set => _supportMarkupExtensionsWithDuplicateArity = value;
    }
}
