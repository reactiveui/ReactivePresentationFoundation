// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Specifies settings for reading a XAML object graph.</summary>
public class XamlObjectReaderSettings : XamlReaderSettings
{
    /// <summary>The explicit content visibility setting.</summary>
    private bool _requireExplicitContentVisibility;

    /// <summary>Initializes a new instance of the <see cref="XamlObjectReaderSettings"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1433", Justification = "The explicit constructor retains the canonical constructor and a measurable executable contract.")]
    public XamlObjectReaderSettings()
    {
    }

    /// <summary>Gets or sets a value indicating whether content visibility must be explicitly declared.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool RequireExplicitContentVisibility
    {
        get => _requireExplicitContentVisibility;
        set => _requireExplicitContentVisibility = value;
    }
}
