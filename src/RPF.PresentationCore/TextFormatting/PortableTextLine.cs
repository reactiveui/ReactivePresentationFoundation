// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>A formatted line of text made of shaped segments, with metrics, hit testing, caret navigation and drawing.</summary>
internal sealed partial class PortableTextLine : TextLine
{
    /// <summary>The geometry of the line.</summary>
    private readonly LineLayout _layout;

    /// <summary>The caret map, created on first use.</summary>
    private LineCaretMap? _caretMap;

    /// <summary>The ink bounds of the line relative to the origin, or null before they are computed.</summary>
    private Rect? _bounds;

    /// <summary>Whether the line was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="PortableTextLine"/> class.</summary>
    /// <param name="layout">The geometry of the line.</param>
    internal PortableTextLine(LineLayout layout)
        : base(layout.PixelsPerDip) => _layout = layout;

    /// <inheritdoc/>
    public override bool HasOverflowed => _layout.HasOverflowed;

    /// <inheritdoc/>
    public override int Length => _layout.Length;

    /// <inheritdoc/>
    public override int TrailingWhitespaceLength => _layout.TrailingLength;

    /// <inheritdoc/>
    public override int DependentLength => _layout.DependentLength;

    /// <inheritdoc/>
    public override bool IsTruncated => _layout.IsTruncated;

    /// <inheritdoc/>
    public override int NewlineLength => _layout.NewlineLength;

    /// <inheritdoc/>
    public override double Start => _layout.Units.ToReal(_layout.ContentStart - _layout.TextStart);

    /// <inheritdoc/>
    public override double Width => _layout.Units.ToReal(_layout.ContentWidth + _layout.TextStart);

    /// <inheritdoc/>
    public override double WidthIncludingTrailingWhitespace => _layout.Units.ToReal(_layout.ContentWidth + _layout.TrailingWidth + _layout.TextStart);

    /// <inheritdoc/>
    public override double Height => _layout.Units.ToReal(_layout.Height);

    /// <inheritdoc/>
    public override double TextHeight => _layout.Units.ToReal(_layout.TextHeight);

    /// <inheritdoc/>
    public override double Baseline => _layout.Units.ToReal(_layout.Baseline);

    /// <inheritdoc/>
    public override double TextBaseline => _layout.Units.ToReal(_layout.TextBaseline);

    /// <inheritdoc/>
    public override double MarkerBaseline => Baseline;

    /// <inheritdoc/>
    public override double MarkerHeight => Height;

    /// <inheritdoc/>
    public override double Extent => GetBounds().Height;

    /// <inheritdoc/>
    public override double OverhangLeading => _layout.IsRightToLeft ? ParagraphWidthReal - Start - GetBounds().Right : GetBounds().Left - Start;

    /// <inheritdoc/>
    public override double OverhangTrailing => _layout.IsRightToLeft ? GetBounds().Left - (ParagraphWidthReal - Start - Width) : Start + Width - GetBounds().Right;

    /// <inheritdoc/>
    public override double OverhangAfter => GetBounds().Bottom - Height;

    /// <summary>Gets the paragraph width of the line in device-independent units.</summary>
    private double ParagraphWidthReal => _layout.Units.ToReal(_layout.ParagraphWidth);

    /// <inheritdoc/>
    public override void Dispose() => _disposed = true;

    /// <inheritdoc/>
    public override TextLineBreak GetTextLineBreak()
    {
        ThrowIfDisposed();
        return _layout.Break!;
    }

    /// <summary>Gets the caret map of the line.</summary>
    /// <returns>The caret map.</returns>
    private LineCaretMap GetCaretMap()
    {
        ThrowIfDisposed();
        return _caretMap ??= new(_layout);
    }

    /// <summary>Throws when the line was disposed.</summary>
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
