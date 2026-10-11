// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Provides paragraph-level formatting properties that may vary between paragraphs.</summary>
public abstract class TextParagraphProperties
{
    /// <summary>The number of em units between default tab stops.</summary>
    private const int DefaultTabEmCount = 4;

    /// <summary>Initializes a new instance of the <see cref="TextParagraphProperties"/> class.</summary>
    protected TextParagraphProperties()
    {
    }

    /// <summary>Gets the direction in which text advances.</summary>
    public abstract FlowDirection FlowDirection
    {
        get;
    }

    /// <summary>Gets the alignment of inline content within the paragraph.</summary>
    public abstract TextAlignment TextAlignment
    {
        get;
    }

    /// <summary>Gets the line height of the paragraph.</summary>
    public abstract double LineHeight
    {
        get;
    }

    /// <summary>Gets whether this is the first line of the paragraph.</summary>
    public abstract bool FirstLineInParagraph
    {
        get;
    }

    /// <summary>Gets whether a formatted line may always be collapsed.</summary>
    /// <remarks>The default is <see langword="false"/>; only lines that overflow the paragraph width are collapsed.</remarks>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF explicit virtual accessor metadata without compiler-generated accessor attributes.")]
    public virtual bool AlwaysCollapsible
    {
        get
        {
            return false;
        }
    }

    /// <summary>Gets the default text run properties for the paragraph.</summary>
    public abstract TextRunProperties DefaultTextRunProperties
    {
        get;
    }

    /// <summary>Gets decorations applied to every run in the line, in addition to per-run decorations.</summary>
    /// <returns>The paragraph decorations, or <see langword="null"/> when no paragraph decorations are specified.</returns>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF explicit virtual accessor metadata without compiler-generated accessor attributes.")]
    [SuppressMessage("Design", "SST2306", Justification = "WPF's virtual paragraph decoration default is null, not an empty collection.")]
    public virtual TextDecorationCollection TextDecorations
    {
        get
        {
            return null;
        }
    }

    /// <summary>Gets how text wraps at the flow edge of its containing block.</summary>
    public abstract TextWrapping TextWrapping
    {
        get;
    }

    /// <summary>Gets marker characteristics for the first line in the paragraph.</summary>
    public abstract TextMarkerProperties TextMarkerProperties
    {
        get;
    }

    /// <summary>Gets the indentation of a line.</summary>
    public abstract double Indent
    {
        get;
    }

    /// <summary>Gets the paragraph indentation.</summary>
    /// <returns>Zero unless overridden.</returns>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF explicit virtual accessor metadata without compiler-generated accessor attributes.")]
    public virtual double ParagraphIndent
    {
        get
        {
            return 0;
        }
    }

    /// <summary>Gets the default incremental tab distance.</summary>
    /// <returns>Four times the default run's font rendering em size.</returns>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF explicit virtual accessor metadata without compiler-generated accessor attributes.")]
    public virtual double DefaultIncrementalTab
    {
        get
        {
            return DefaultTabEmCount * DefaultTextRunProperties.FontRenderingEmSize;
        }
    }

    /// <summary>Gets the explicit tab stop definitions for the paragraph.</summary>
    /// <returns>The tab stop list, or <see langword="null"/> when no explicit tabs are specified.</returns>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF's explicit virtual accessor metadata without compiler-generated accessor attributes.")]
    [SuppressMessage("Design", "SST2306", Justification = "WPF's virtual tab-stop default is null, not an empty collection.")]
    public virtual IList<TextTabProperties> Tabs
    {
        get
        {
            return null;
        }
    }

    /// <summary>Gets or sets the lexical service that hyphenates the text of the paragraph (internal in WPF).</summary>
    internal virtual TextLexicalService Hyphenator { get; set; }
}
