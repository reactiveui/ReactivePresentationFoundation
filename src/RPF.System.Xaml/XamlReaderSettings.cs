// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Specifies settings shared by XAML readers.</summary>
public class XamlReaderSettings
{
    /// <summary>The protected root member setting.</summary>
    private bool _allowProtectedMembersOnRoot;

    /// <summary>The retained base URI.</summary>
    private Uri _baseUri;

    /// <summary>The property element UID setting.</summary>
    private bool _ignoreUidsOnPropertyElements;

    /// <summary>The retained local assembly.</summary>
    private Assembly _localAssembly;

    /// <summary>The line information setting.</summary>
    private bool _provideLineInfo;

    /// <summary>The string value setting.</summary>
    private bool _valuesMustBeString;

    /// <summary>Initializes a new instance of the <see cref="XamlReaderSettings"/> class.</summary>
    public XamlReaderSettings()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlReaderSettings"/> class using existing settings.</summary>
    /// <param name="settings">The settings to copy, or null to use default settings.</param>
    public XamlReaderSettings(XamlReaderSettings settings)
    {
        if (settings is null)
        {
            return;
        }

        _allowProtectedMembersOnRoot = settings.AllowProtectedMembersOnRoot;
        _baseUri = settings.BaseUri;
        _ignoreUidsOnPropertyElements = settings.IgnoreUidsOnPropertyElements;
        _localAssembly = settings.LocalAssembly;
        _provideLineInfo = settings.ProvideLineInfo;
        _valuesMustBeString = settings.ValuesMustBeString;
    }

    /// <summary>Gets or sets a value indicating whether protected members of the root object are allowed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool AllowProtectedMembersOnRoot
    {
        get => _allowProtectedMembersOnRoot;
        set => _allowProtectedMembersOnRoot = value;
    }

    /// <summary>Gets or sets the base URI used to resolve relative references.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public Uri BaseUri
    {
        get => _baseUri;
        set => _baseUri = value;
    }

    /// <summary>Gets or sets a value indicating whether UIDs on property elements are ignored.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool IgnoreUidsOnPropertyElements
    {
        get => _ignoreUidsOnPropertyElements;
        set => _ignoreUidsOnPropertyElements = value;
    }

    /// <summary>Gets or sets the assembly used for local XAML type resolution.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public Assembly LocalAssembly
    {
        get => _localAssembly;
        set => _localAssembly = value;
    }

    /// <summary>Gets or sets a value indicating whether line information is provided.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool ProvideLineInfo
    {
        get => _provideLineInfo;
        set => _provideLineInfo = value;
    }

    /// <summary>Gets or sets a value indicating whether values must be strings.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool ValuesMustBeString
    {
        get => _valuesMustBeString;
        set => _valuesMustBeString = value;
    }
}
