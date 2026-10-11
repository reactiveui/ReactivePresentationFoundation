// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Terminal behavior adapted from dotnet/wpf v10.0.13 SimpleTextLine.cs under the .NET Foundation MIT license.

namespace System.Windows.Media.TextFormatting;

/// <summary>A line consisting solely of a single line or paragraph terminator, with no drawable content.</summary>
/// <param name="firstIndex">The source index.</param>
/// <param name="terminal">The retained source run.</param>
/// <param name="length">The remaining length of the retained cache span.</param>
/// <param name="pixelsPerDip">The source display scale.</param>
/// <param name="height">The family line spacing rounded to ideal resolution.</param>
/// <param name="baseline">The family baseline rounded to ideal resolution.</param>
/// <param name="layout">The quantized drawing width and alignment offset.</param>
internal sealed class TerminalTextLine(int firstIndex, TextEndOfLine terminal, int length, double pixelsPerDip, double height, double baseline, (double ParagraphWidth, double Start) layout)
    : TextLine(pixelsPerDip)
{
    /// <summary>The source index parameter name used by native WPF.</summary>
    private const string SourceIndexParameter = "cpFirst";

    /// <inheritdoc/>
    public override bool HasOverflowed => false;

    /// <inheritdoc/>
    public override bool HasCollapsed => false;

    /// <inheritdoc/>
    public override int Length => length;

    /// <inheritdoc/>
    public override int TrailingWhitespaceLength => length;

    /// <inheritdoc/>
    public override int DependentLength => 0;

    /// <inheritdoc/>
    public override int NewlineLength => length;

    /// <inheritdoc/>
    public override double Start => layout.Start;

    /// <inheritdoc/>
    public override double Width => 0;

    /// <inheritdoc/>
    public override double WidthIncludingTrailingWhitespace => 0;

    /// <inheritdoc/>
    public override double Height => height;

    /// <inheritdoc/>
    public override double TextHeight => height;

    /// <inheritdoc/>
    public override double Extent => 0;

    /// <inheritdoc/>
    public override double Baseline => baseline;

    /// <inheritdoc/>
    public override double TextBaseline => baseline;

    /// <inheritdoc/>
    public override double MarkerBaseline => baseline;

    /// <inheritdoc/>
    public override double MarkerHeight => height;

    /// <inheritdoc/>
    public override double OverhangLeading => 0;

    /// <inheritdoc/>
    public override double OverhangTrailing => 0;

    /// <inheritdoc/>
    public override double OverhangAfter => -height;

    /// <inheritdoc/>
    public override void Dispose()
    {
    }

    /// <inheritdoc/>
    public override void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var guidelines = new GuidelineSet(null, [origin.Y + baseline, 0], true);
        guidelines.Freeze();
        var drawing = new DrawingGroup { GuidelineSet = guidelines };
        if (inversion == InvertAxes.None)
        {
            drawingContext.DrawDrawing(drawing);
            return;
        }

        var horizontal = (inversion & InvertAxes.Horizontal) != 0;
        var vertical = (inversion & InvertAxes.Vertical) != 0;
        drawingContext.PushTransform(new MatrixTransform(horizontal ? -1 : 1, 0, 0, vertical ? -1 : 1, horizontal ? layout.ParagraphWidth : 0, vertical ? height : 0));
        try
        {
            drawingContext.DrawDrawing(drawing);
        }
        finally
        {
            drawingContext.Pop();
        }
    }

    /// <inheritdoc/>
    public override TextLine Collapse(params TextCollapsingProperties[] collapsingPropertiesList) => this;

    /// <inheritdoc/>
    public override IList<TextCollapsedRange> GetTextCollapsedRanges() => null!;

    /// <inheritdoc/>
    public override CharacterHit GetCharacterHitFromDistance(double distance) => new(firstIndex, 0);

    /// <inheritdoc/>
    public override double GetDistanceFromCharacterHit(CharacterHit characterHit)
    {
        VerifyHit(characterHit);
        return layout.Start;
    }

    /// <inheritdoc/>
    public override CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)
    {
        VerifyHit(characterHit);
        return characterHit;
    }

    /// <inheritdoc/>
    public override CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)
    {
        VerifyHit(characterHit);
        return characterHit.FirstCharacterIndex > firstIndex || characterHit.TrailingLength != 0 ? new(firstIndex, 0) : characterHit;
    }

    /// <inheritdoc/>
    public override CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit) => GetPreviousCaretCharacterHit(characterHit);

    /// <inheritdoc/>
    public override IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength)
    {
        ArgumentOutOfRangeException.ThrowIfZero(textLength);
        if (textLength < 0)
        {
            firstTextSourceCharacterIndex = unchecked(firstTextSourceCharacterIndex + textLength);
            textLength = unchecked(-textLength);
        }

        if (firstTextSourceCharacterIndex < firstIndex)
        {
            textLength = unchecked(textLength + firstTextSourceCharacterIndex - firstIndex);
            firstTextSourceCharacterIndex = firstIndex;
        }

        if (unchecked(firstTextSourceCharacterIndex + textLength) > firstIndex + Length)
        {
            textLength = firstIndex + Length - firstTextSourceCharacterIndex;
        }

        VerifyHit(new(firstTextSourceCharacterIndex, 0));
        VerifyHit(new(unchecked(firstTextSourceCharacterIndex + textLength), 0));
        return [new(new(layout.Start, 0, 0, height), FlowDirection.LeftToRight, null!)];
    }

    /// <inheritdoc/>
    public override IList<TextSpan<TextRun>> GetTextRunSpans() => [new(length, terminal)];

    /// <inheritdoc/>
    public override IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns() => [];

    /// <inheritdoc/>
    public override TextLineBreak GetTextLineBreak() => default(TextLineBreak)!;

    /// <summary>Preserves WPF's caret range checks and parameter names.</summary>
    /// <param name="characterHit">The caret position.</param>
    private void VerifyHit(CharacterHit characterHit)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(firstIndex, characterHit.FirstCharacterIndex, SourceIndexParameter);
        ArgumentOutOfRangeException.ThrowIfLessThan(firstIndex, characterHit.FirstCharacterIndex - Length, SourceIndexParameter);
        ArgumentOutOfRangeException.ThrowIfNegative(characterHit.TrailingLength, "cchLength");
    }
}
