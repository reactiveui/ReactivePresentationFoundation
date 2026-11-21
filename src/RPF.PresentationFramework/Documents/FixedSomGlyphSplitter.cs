// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMPageConstructor.cs.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// Splits the text of one <see cref="Glyphs"/> element where it holds a space that is much wider than the space of its font and a vertical ruling line crosses:
/// such a space separates two cells of a table that one element draws.
/// </summary>
internal sealed class FixedSomGlyphSplitter
{
    /// <summary>The ratio of the width that a space is given to the width of the space of its font above which the space may separate cells.</summary>
    private const double WideSpaceRatio = 2;

    /// <summary>The space character.</summary>
    private const char Space = ' ';

    /// <summary>The glyph run of the element.</summary>
    private readonly GlyphRun _glyphRun;

    /// <summary>The text of the element.</summary>
    private readonly string _text;

    /// <summary>The ruling lines of the page.</summary>
    private readonly FixedSomLineCollection _lines;

    /// <summary>The transform from the element to the page.</summary>
    private readonly GeneralTransform _transform;

    /// <summary>The alignment box of the glyph run in the coordinates of the element.</summary>
    private readonly Rect _box;

    /// <summary>The parts that were found.</summary>
    private readonly List<Segment> _segments = [];

    /// <summary>The start of the part that is being found.</summary>
    private int _start;

    /// <summary>The left edge of the part that is being found.</summary>
    private double _lastX;

    /// <summary>The distance from the origin of the glyph run to the space that is looked at.</summary>
    private double _cumulative;

    /// <summary>The index of the glyph that the sum of the advances starts at.</summary>
    private int _lastAdvanceIndex;

    /// <summary>Initializes a new instance of the <see cref="FixedSomGlyphSplitter"/> class.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="glyphRun">The glyph run of the element.</param>
    /// <param name="page">The page.</param>
    /// <param name="lines">The ruling lines of the page.</param>
    private FixedSomGlyphSplitter(Glyphs glyphs, GlyphRun glyphRun, FixedPage page, FixedSomLineCollection lines)
    {
        _glyphRun = glyphRun;
        _text = glyphs.UnicodeString;
        _lines = lines;
        _transform = glyphs.TransformToAncestor(page);
        _box = glyphRun.ComputeAlignmentBox();
        _box.Offset(glyphRun.BaselineOrigin.X, glyphRun.BaselineOrigin.Y);
        _lastX = _box.Left;
    }

    /// <summary>Splits an element.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="glyphRun">The glyph run of the element.</param>
    /// <param name="page">The page.</param>
    /// <param name="lines">The ruling lines of the page.</param>
    /// <returns>The parts in order; one part for the whole text when no line separates it.</returns>
    internal static List<Segment> Split(Glyphs glyphs, GlyphRun glyphRun, FixedPage page, FixedSomLineCollection lines)
    {
        var splitter = new FixedSomGlyphSplitter(glyphs, glyphRun, page, lines);
        splitter.Run();
        return splitter._segments;
    }

    /// <summary>Goes through the spaces of the text.</summary>
    private void Run()
    {
        var index = -1;
        do
        {
            index = _text.IndexOf(Space, index + 1);
            if (index >= 0)
            {
                CheckSpace(index);
            }
        }
        while (index >= 0 && index < _text.Length - 1);

        if (_start >= _text.Length)
        {
            return;
        }

        _segments.Add(new(_start, _text.Length, new Rect(_lastX, _box.Top, _box.Right - _lastX, _box.Height)));
    }

    /// <summary>Ends the part that is being found at a space and starts the next one behind it.</summary>
    /// <param name="index">The index of the space.</param>
    /// <param name="advance">The width of the characters of the part.</param>
    /// <param name="fontAdvance">The width of the space in its font.</param>
    /// <param name="specified">The width that the space is given.</param>
    private void Cut(int index, double advance, double fontAdvance, double specified)
    {
        var end = (index == 0 || _text[index - 1] == Space) && index != _text.Length - 1 ? index + 1 : index;
        if (_start < end)
        {
            _segments.Add(new(_start, end, new Rect(_lastX, _box.Top, advance + fontAdvance, _box.Height)));
        }

        _lastX = _lastX + advance + specified;
        _start = index + 1;
    }

    /// <summary>Splits the text at a space when the space is wide and a vertical line crosses it.</summary>
    /// <param name="index">The index of the space.</param>
    private void CheckSpace(int index)
    {
        var clusters = _glyphRun.ClusterMap;
        var glyphIndex = clusters is { Count: > 0 } ? clusters[index] : index;
        var fontAdvance = _glyphRun.GlyphTypeface.AdvanceWidths[_glyphRun.GlyphIndices[glyphIndex]] * _glyphRun.FontRenderingEmSize;
        var specified = _glyphRun.AdvanceWidths[glyphIndex];
        if ((specified / fontAdvance) <= WideSpaceRatio)
        {
            return;
        }

        var advance = 0.0;
        for (var i = _lastAdvanceIndex; i < glyphIndex; i++)
        {
            advance += _glyphRun.AdvanceWidths[i];
        }

        _cumulative += advance;
        _lastAdvanceIndex = glyphIndex + 1;
        var left = _glyphRun.BaselineOrigin.X + _cumulative;
        var crossing = _transform.TransformBounds(new(left, _box.Top, specified, _box.Height));
        if (_lines.IsVerticallySeparated(crossing.Left, crossing.Top, crossing.Right, crossing.Bottom))
        {
            Cut(index, advance, fontAdvance, specified);
        }

        _cumulative += specified;
    }

    /// <summary>Gets the part of the text of an element that is read as one run.</summary>
    /// <param name="Start">The index of the first character.</param>
    /// <param name="End">The index behind the last character.</param>
    /// <param name="Bounds">The bounds of the part in the coordinates of the element.</param>
    internal readonly record struct Segment(int Start, int End, Rect Bounds);
}
