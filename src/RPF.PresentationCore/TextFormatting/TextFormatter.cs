// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Public contract adapted from dotnet/wpf v10.0.13 under the .NET Foundation MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Provides text line formatting and paragraph measurement services.</summary>
/// <remarks>
/// The portable factory measures empty paragraphs consisting of a positive-length line or paragraph
/// terminator with default left-to-right layout, no indentation or marker, and a finite positive
/// font size and display scale. A client-owned run cache can retain those terminators for
/// subsequent measurements and line formatting. Terminal runs can
/// be retained as reference-coalesced cache spans, including suffixes fetched from inside a span.
/// Terminal runs whose end source index exceeds <see cref="int.MaxValue"/> are unsupported.
/// In ideal mode, terminal-only paragraphs can
/// be formatted into lines when their font family supplies supported baseline and line-spacing metrics,
/// with no decorations, always-collapsible layout or previous line break. These lines retain the
/// terminal source run and family metrics without generating glyphs. General run caching, display-mode
/// line formatting and other paragraph content remain unsupported; requests outside these bounds throw
/// <see cref="NotSupportedException"/>.
/// Terminal line drawing supports non-inverted axes and retains an empty drawing group. WPF's
/// baseline guideline semantics are not yet represented by the portable drawing infrastructure.
/// Applications can derive a formatter to provide additional layout behavior.
/// Negative source indices in portable paragraph measurement throw <see cref="NotSupportedException"/>
/// to avoid the unrecoverable native failure observed in WPF for that input.
/// </remarks>
[SuppressMessage("Design", "SST2300", Justification = "WPF exposes virtual no-op Dispose without a protected Dispose(bool) extension point.")]
public abstract class TextFormatter : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="TextFormatter"/> class.</summary>
    protected TextFormatter()
    {
    }

    /// <summary>Creates a formatter using ideal text metrics.</summary>
    /// <returns>A portable formatter.</returns>
    public static TextFormatter Create() => Create(TextFormattingMode.Ideal);

    /// <summary>Creates a formatter using the requested text metric mode.</summary>
    /// <param name="textFormattingMode">The metric mode.</param>
    /// <returns>A portable formatter.</returns>
    public static TextFormatter Create(TextFormattingMode textFormattingMode)
    {
        if (textFormattingMode is not TextFormattingMode.Ideal and not TextFormattingMode.Display)
        {
            throw new InvalidEnumArgumentException(nameof(textFormattingMode), (int)textFormattingMode, typeof(TextFormattingMode));
        }

        return new PortableTextFormatter(textFormattingMode);
    }

    /// <summary>Releases resources owned by the formatter.</summary>
    [SuppressMessage("Usage", "CA1816", Justification = "WPF requires a no-op base Dispose; resource ownership and finalization belong to derived formatters.")]
    public virtual void Dispose()
    {
    }

    /// <summary>Formats a line starting at the specified source index.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The first source index.</param>
    /// <param name="paragraphWidth">The available paragraph width.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="previousLineBreak">The previous line's continuation state, or null.</param>
    /// <returns>The formatted line.</returns>
    public abstract TextLine FormatLine(TextSource textSource, int firstCharIndex, double paragraphWidth, TextParagraphProperties paragraphProperties, TextLineBreak previousLineBreak);

    /// <summary>Formats a line using a client-owned run cache.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The first source index.</param>
    /// <param name="paragraphWidth">The available paragraph width.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="previousLineBreak">The previous line's continuation state, or null.</param>
    /// <param name="textRunCache">The client-owned run cache.</param>
    /// <returns>The formatted line.</returns>
    public abstract TextLine FormatLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache);

    /// <summary>Measures the smallest and largest paragraph widths.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The first source index.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <returns>The paragraph width limits.</returns>
    public abstract MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex, TextParagraphProperties paragraphProperties);

    /// <summary>Measures paragraph widths using a client-owned run cache.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The first source index.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="textRunCache">The client-owned run cache.</param>
    /// <returns>The paragraph width limits.</returns>
    public abstract MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex, TextParagraphProperties paragraphProperties, TextRunCache textRunCache);

    /// <summary>Formats the line of a paragraph that has an exact length (internal in WPF, where it re-creates the line of a breakpoint).</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The first source index of the line.</param>
    /// <param name="lineLength">The number of source positions the line must have.</param>
    /// <param name="paragraphWidth">The width of the paragraph.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="previousLineBreak">The break record of the previous line.</param>
    /// <param name="textRunCache">The client-owned run cache.</param>
    /// <returns>The line.</returns>
    internal virtual TextLine RecreateLine(
        TextSource textSource,
        int firstCharIndex,
        int lineLength,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache) =>
        throw new NotSupportedException();

    /// <summary>Breaks a paragraph into lines of the least total demerits (internal in WPF, where it needs the native paragraph breaking session).</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The first source index of the paragraph.</param>
    /// <param name="paragraphWidth">The width of the paragraph.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="previousLineBreak">The break record of the previous line.</param>
    /// <param name="textRunCache">The client-owned run cache.</param>
    /// <returns>The paragraph cache that holds the lengths of the lines.</returns>
    internal virtual TextParagraphCache CreateParagraphCache(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache) =>
        throw new NotSupportedException();
}
