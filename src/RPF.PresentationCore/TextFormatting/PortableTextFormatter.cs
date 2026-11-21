// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Provides the portable formatter entry points while layout support is incomplete.</summary>
/// <param name="formattingMode">The requested metric mode.</param>
internal sealed partial class PortableTextFormatter(TextFormattingMode formattingMode) : TextFormatter
{
    /// <summary>The number of ideal units per device-independent pixel.</summary>
    private const double IdealUnitsPerDip = 300;

    /// <inheritdoc/>
    public override TextLine FormatLine(TextSource textSource, int firstCharIndex, double paragraphWidth, TextParagraphProperties paragraphProperties, TextLineBreak? previousLineBreak) =>
        FormatLine(textSource, firstCharIndex, paragraphWidth, paragraphProperties, previousLineBreak, new());

    /// <inheritdoc/>
    public override TextLine FormatLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak? previousLineBreak,
        TextRunCache textRunCache)
    {
        ValidateArguments(textSource, paragraphWidth, paragraphProperties, textRunCache);
        var properties = paragraphProperties.DefaultTextRunProperties;
        if (firstCharIndex < 0 || !IsPositiveFinite(properties.FontRenderingEmSize) || !IsPositiveFinite(textSource.PixelsPerDip))
        {
            throw new NotSupportedException("Portable lines require a non-negative source index and positive finite metrics.");
        }

        var terminalLayout = previousLineBreak is null && HasDefaultTerminalLineLayout(paragraphProperties);
        if (terminalLayout && !CanMeasureDisplayMetrics(properties))
        {
            throw new NotSupportedException("Portable Display line formatting requires explicitly assigned nonzero anonymous composite family metrics or a resolvable font file.");
        }

        var terminal = terminalLayout ? TryFetchTerminal(textSource, firstCharIndex, textRunCache, true) : default;
        return terminal.Run is { } run
            ? FormatTerminalLine(textSource, firstCharIndex, paragraphWidth, paragraphProperties, run, terminal.Length)
            : FormatTextLine(textSource, firstCharIndex, paragraphWidth, paragraphProperties, previousLineBreak, textRunCache);
    }

    /// <inheritdoc/>
    public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex, TextParagraphProperties paragraphProperties) =>
        FormatMinMaxParagraphWidth(textSource, firstCharIndex, paragraphProperties, new());

    /// <inheritdoc/>
    public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex, TextParagraphProperties paragraphProperties, TextRunCache textRunCache)
    {
        ValidateArguments(textSource, 0, paragraphProperties, textRunCache);
        if (firstCharIndex < 0)
        {
            throw new NotSupportedException("Negative paragraph source indices can cause unrecoverable native WPF failures and are not supported.");
        }

        if (paragraphProperties.Indent != 0 || paragraphProperties.ParagraphIndent != 0
            || paragraphProperties.TextMarkerProperties is not null)
        {
            throw new NotSupportedException("Portable TextFormatter paragraph indentation and markers are not implemented.");
        }

        if (!HasSupportedTerminalParagraphLayout(paragraphProperties)
            || !IsPositiveFinite(paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize)
            || !IsPositiveFinite(textSource.PixelsPerDip))
        {
            throw new NotSupportedException("Portable terminal paragraph measurement requires left-to-right flow, left/right/center alignment, supported wrapping and positive finite metrics.");
        }

        if (TryFetchTerminal(textSource, firstCharIndex, textRunCache, false) is not ({ } run, _))
        {
            throw new NotSupportedException("Portable TextFormatter supports only line or paragraph terminators whose end source index fits in Int32.");
        }

        run.Properties?.PixelsPerDip = textSource.PixelsPerDip;
        return new(0, 0);
    }

    /// <summary>Retrieves the run at an index and reports it when it is a terminator the terminal path supports.</summary>
    /// <param name="textSource">The requested source.</param>
    /// <param name="index">The source position.</param>
    /// <param name="textRunCache">The client-owned cache.</param>
    /// <param name="retainOthers">Whether a run that is not a terminator stays in the cache.</param>
    /// <returns>The terminator and the remaining length of its retained span, or nothing when the run is not a terminator.</returns>
    private static (TextEndOfLine? Run, int Length) TryFetchTerminal(TextSource textSource, int index, TextRunCache textRunCache, bool retainOthers)
    {
        var storage = GetStorage(textRunCache);
        var (run, length) = storage.Get(index);
        if (run is null)
        {
            run = textSource.GetTextRun(index);
            if (run is not null && run.Length > int.MaxValue - index)
            {
                throw new NotSupportedException("Portable TextFormatter supports only line or paragraph terminators whose end source index fits in Int32.");
            }

            if (run is null || (run is not TextEndOfLine && !retainOthers))
            {
                return default;
            }

            storage.Set(index, run);
            length = storage.Get(index).Length;
        }

        return run is TextEndOfLine terminal ? (terminal, length) : default;
    }

    /// <summary>Gets the run store of a cache, creating it when the cache holds none.</summary>
    /// <param name="textRunCache">The client-owned cache.</param>
    /// <returns>The run store.</returns>
    private static TextRunSpanCache GetStorage(TextRunCache textRunCache)
    {
        if (textRunCache.Storage is not TextRunSpanCache storage)
        {
            storage = new();
            textRunCache.Storage = storage;
        }

        return storage;
    }

    /// <summary>Checks the layout covered by terminal-only paragraph measurement.</summary>
    /// <param name="properties">The paragraph settings.</param>
    /// <returns>Whether the requested layout is supported.</returns>
    private static bool HasSupportedTerminalParagraphLayout(TextParagraphProperties properties) =>
        properties.FlowDirection == FlowDirection.LeftToRight
        && HasSupportedTerminalAlignmentAndWrapping(properties)
        && properties.LineHeight == 0;

    /// <summary>Checks the alignment and wrapping supported by terminal-only line formatting.</summary>
    /// <param name="properties">The paragraph settings.</param>
    /// <returns>Whether the terminal line layout is supported.</returns>
    private static bool HasDefaultTerminalLineLayout(TextParagraphProperties properties) =>
        properties.FlowDirection == FlowDirection.LeftToRight
        && HasSupportedTerminalAlignmentAndWrapping(properties)
        && properties.LineHeight == 0
        && properties.Indent == 0 && properties.ParagraphIndent == 0
        && properties.TextMarkerProperties is null && !properties.AlwaysCollapsible
        && properties.TextDecorations is not { Count: > 0 }
        && properties.DefaultTextRunProperties.TextDecorations is not { Count: > 0 };

    /// <summary>Checks the supported SimpleTextLine alignment and wrapping values.</summary>
    /// <param name="properties">The paragraph settings.</param>
    /// <returns>Whether both enum values are supported.</returns>
    private static bool HasSupportedTerminalAlignmentAndWrapping(TextParagraphProperties properties) =>
        properties.TextAlignment is TextAlignment.Left or TextAlignment.Right or TextAlignment.Center
        && properties.TextWrapping is TextWrapping.Wrap or TextWrapping.NoWrap or TextWrapping.WrapWithOverflow;

    /// <summary>Checks whether a font size or display scale is usable.</summary>
    /// <param name="value">The requested metric.</param>
    /// <returns>Whether the metric is finite and positive.</returns>
    private static bool IsPositiveFinite(double value) => double.IsFinite(value) && value > 0;

    /// <summary>Checks the preconditions enforced by the WPF formatter.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="paragraphWidth">The paragraph width.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="textRunCache">The run cache.</param>
    private static void ValidateArguments(TextSource textSource, double paragraphWidth, TextParagraphProperties paragraphProperties, TextRunCache textRunCache)
    {
        const double MaximumWidth = 0x3FFFFFFE * (1.0 / 300);
        const double MaximumEmMultiplier = 100;
        ArgumentNullException.ThrowIfNull(textSource);
        ArgumentNullException.ThrowIfNull(textRunCache);
        ArgumentNullException.ThrowIfNull(paragraphProperties);
        ArgumentNullException.ThrowIfNull(paragraphProperties.DefaultTextRunProperties, "paragraphProperties.DefaultTextRunProperties");
        ArgumentNullException.ThrowIfNull(paragraphProperties.DefaultTextRunProperties.Typeface, "paragraphProperties.DefaultTextRunProperties.Typeface");
        ArgumentOutOfRangeException.ThrowIfEqual(paragraphWidth, double.NaN);
        ArgumentOutOfRangeException.ThrowIfNegative(paragraphWidth);
        ArgumentOutOfRangeException.ThrowIfEqual(paragraphWidth, double.PositiveInfinity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphWidth, MaximumWidth);
        ArgumentOutOfRangeException.ThrowIfNegative(paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize, "paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize,
            MaximumWidth / MaximumEmMultiplier,
            "paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.Indent, MaximumWidth, "paragraphProperties.Indent");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.LineHeight, MaximumWidth, "paragraphProperties.LineHeight");
        ArgumentOutOfRangeException.ThrowIfNegative(paragraphProperties.DefaultIncrementalTab, "paragraphProperties.DefaultIncrementalTab");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.DefaultIncrementalTab, MaximumWidth, "paragraphProperties.DefaultIncrementalTab");
    }

    /// <summary>Determines whether the formatter can derive Display line metrics for a font.</summary>
    /// <param name="properties">The default run properties.</param>
    /// <returns>Whether the mode is Ideal, the family carries explicit metrics, or a font file resolves.</returns>
    private bool CanMeasureDisplayMetrics(TextRunProperties properties) =>
        formattingMode != TextFormattingMode.Display
        || properties.Typeface.FontFamily.TryGetExplicitCompositeMetrics(out _, out _)
        || TextFaceResolver.TryResolveFile(properties.Typeface, out _)
        || (TextServices.Measurer is not null && TextFaceResolver.TryResolve(properties.Typeface, out _));

    /// <summary>Formats a line that consists of a single terminator.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The source index.</param>
    /// <param name="paragraphWidth">The paragraph width.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="run">The terminator.</param>
    /// <param name="length">The remaining length of the retained span.</param>
    /// <returns>The terminal line.</returns>
    private TerminalTextLine FormatTerminalLine(TextSource textSource, int firstCharIndex, double paragraphWidth, TextParagraphProperties paragraphProperties, TextEndOfLine run, int length)
    {
        var properties = paragraphProperties.DefaultTextRunProperties;
        var family = properties.Typeface.FontFamily;
        double baselineRatio = 0;
        double spacingRatio = 0;
        if (formattingMode == TextFormattingMode.Display && !family.TryGetExplicitCompositeMetrics(out baselineRatio, out spacingRatio))
        {
            throw new NotSupportedException("Portable Display line formatting requires explicitly assigned nonzero anonymous composite family metrics.");
        }

        run.Properties?.PixelsPerDip = textSource.PixelsPerDip;
        var (height, baseline) = GetTerminalMetrics(family, properties.FontRenderingEmSize, textSource.PixelsPerDip, baselineRatio, spacingRatio);
        var layout = GetTerminalLayout(paragraphWidth, paragraphProperties.TextAlignment, textSource.PixelsPerDip);
        return new(firstCharIndex, run, length, textSource.PixelsPerDip, height, baseline, layout);
    }

    /// <summary>Quantizes alignment in ideal units before converting the drawing width and offset independently.</summary>
    /// <param name="paragraphWidth">The requested paragraph width.</param>
    /// <param name="alignment">The requested alignment.</param>
    /// <param name="pixelsPerDip">The display scale.</param>
    /// <returns>The quantized drawing width and alignment offset.</returns>
    private (double ParagraphWidth, double Start) GetTerminalLayout(double paragraphWidth, TextAlignment alignment, double pixelsPerDip)
    {
        const double CenterFraction = 0.5;
        var idealWidth = paragraphWidth > 0 ? Math.Max(1, Math.Floor(paragraphWidth * IdealUnitsPerDip)) : 0;
        var idealStart = alignment switch
        {
            TextAlignment.Right => idealWidth,
            TextAlignment.Center => Math.Round(idealWidth * CenterFraction),
            _ => 0,
        };
        return (GetTerminalCoordinate(idealWidth, pixelsPerDip), GetTerminalCoordinate(idealStart, pixelsPerDip));
    }

    /// <summary>Converts a paragraph width or alignment offset from ideal units to the selected metric mode.</summary>
    /// <param name="idealCoordinate">The coordinate in ideal units.</param>
    /// <param name="pixelsPerDip">The display scale.</param>
    /// <returns>The quantized coordinate.</returns>
    private double GetTerminalCoordinate(double idealCoordinate, double pixelsPerDip)
    {
        var width = idealCoordinate * (1.0 / IdealUnitsPerDip);
        return formattingMode == TextFormattingMode.Display && idealCoordinate > 0
            ? Math.Max(1.0 / IdealUnitsPerDip, Math.Round(width * pixelsPerDip) / pixelsPerDip)
            : width;
    }

    /// <summary>Quantizes family metrics before applying the requested display mode.</summary>
    /// <param name="family">The selected family.</param>
    /// <param name="renderingSize">The rendering em size.</param>
    /// <param name="pixelsPerDip">The source display scale.</param>
    /// <param name="baselineRatio">The explicit Display baseline ratio.</param>
    /// <param name="spacingRatio">The explicit Display line spacing ratio.</param>
    /// <returns>The line height and baseline.</returns>
    private (double Height, double Baseline) GetTerminalMetrics(FontFamily family, double renderingSize, double pixelsPerDip, double baselineRatio, double spacingRatio)
    {
        var idealEm = Math.Max(1, Math.Round(renderingSize * IdealUnitsPerDip));
        var height = Math.Round((formattingMode == TextFormattingMode.Display ? spacingRatio : family.LineSpacing) * idealEm) * (1.0 / IdealUnitsPerDip);
        var baseline = Math.Round((formattingMode == TextFormattingMode.Display ? baselineRatio : family.Baseline) * idealEm) * (1.0 / IdealUnitsPerDip);
        if (formattingMode == TextFormattingMode.Display)
        {
            height = height > 0 ? Math.Max(1.0 / IdealUnitsPerDip, Math.Round(height * pixelsPerDip) / pixelsPerDip) : 0;
            baseline = baseline > 0 ? Math.Max(1.0 / IdealUnitsPerDip, Math.Round(baseline * pixelsPerDip) / pixelsPerDip) : 0;
        }

        return (height, baseline);
    }
}
