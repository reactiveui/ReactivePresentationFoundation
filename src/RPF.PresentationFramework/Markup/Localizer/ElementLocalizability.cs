// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Contains localization metadata and the inline formatting tag of an element.</summary>
public class ElementLocalizability
{
    /// <summary>Stores the localization metadata.</summary>
    private LocalizabilityAttribute _attribute;

    /// <summary>Stores the inline formatting tag.</summary>
    private string _formattingTag;

    /// <summary>Initializes a new instance of the <see cref="ElementLocalizability"/> class.</summary>
    public ElementLocalizability()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementLocalizability"/> class with element settings.</summary>
    /// <param name="formattingTag">The tag used for inline formatting.</param>
    /// <param name="attribute">The localization metadata for the element.</param>
    public ElementLocalizability(string formattingTag, LocalizabilityAttribute attribute)
    {
        FormattingTag = formattingTag;
        Attribute = attribute;
    }

    /// <summary>Gets or sets the localization metadata for the element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public LocalizabilityAttribute Attribute
    {
        get => _attribute;
        set => _attribute = value;
    }

    /// <summary>Gets or sets the tag used for inline formatting.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public string FormattingTag
    {
        get => _formattingTag;
        set => _formattingTag = value;
    }
}

#nullable restore annotations
