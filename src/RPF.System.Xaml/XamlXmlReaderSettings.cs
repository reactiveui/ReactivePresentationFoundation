// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Specifies settings for reading XAML from XML.</summary>
public class XamlXmlReaderSettings : XamlReaderSettings
{
    /// <summary>The input ownership setting.</summary>
    private bool _closeInput;

    /// <summary>The XML compatibility processing setting.</summary>
    private bool _skipXmlCompatibilityProcessing;

    /// <summary>The retained XML language.</summary>
    private string _xmlLang;

    /// <summary>The XML whitespace preservation setting.</summary>
    private bool _xmlSpacePreserve;

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReaderSettings"/> class.</summary>
    public XamlXmlReaderSettings()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReaderSettings"/> class using existing settings.</summary>
    /// <param name="settings">The settings to copy, or null to use default settings.</param>
    public XamlXmlReaderSettings(XamlXmlReaderSettings settings)
        : base(settings)
    {
        if (settings is null)
        {
            return;
        }

        _closeInput = settings.CloseInput;
        _skipXmlCompatibilityProcessing = settings.SkipXmlCompatibilityProcessing;
        _xmlLang = settings.XmlLang;
        _xmlSpacePreserve = settings.XmlSpacePreserve;
    }

    /// <summary>Gets or sets a value indicating whether the input is closed when the reader closes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool CloseInput
    {
        get => _closeInput;
        set => _closeInput = value;
    }

    /// <summary>Gets or sets a value indicating whether XML compatibility processing is skipped.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool SkipXmlCompatibilityProcessing
    {
        get => _skipXmlCompatibilityProcessing;
        set => _skipXmlCompatibilityProcessing = value;
    }

    /// <summary>Gets or sets the XML language applied while reading.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public string XmlLang
    {
        get => _xmlLang;
        set => _xmlLang = value;
    }

    /// <summary>Gets or sets a value indicating whether XML whitespace is preserved.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool XmlSpacePreserve
    {
        get => _xmlSpacePreserve;
        set => _xmlSpacePreserve = value;
    }
}
