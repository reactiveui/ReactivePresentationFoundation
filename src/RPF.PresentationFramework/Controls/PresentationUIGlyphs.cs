// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Globalization;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// The glyphs of the buttons of the document viewer tool bar. Generic.xaml of PresentationUI holds them as drawing brushes of thousands of lines; they are kept as
/// text in the form that <see cref="Parse"/> reads, so that building them needs neither XAML nor reflection:
/// <c>g[opacity]</c> opens a drawing group, <c>e</c> closes it, and <c>d brush pen geometry</c> adds a geometry drawing. A brush is <c>-</c>, <c>s#color</c>,
/// <c>lx1,y1,x2,y2/offset:color/...</c> or <c>rcx,cy,rx,ry,ox,oy/offset:color/...</c>. A pen is <c>-</c> or <c>p#color;thickness;startcap;endcap;dashcap;join;miter</c>.
/// A geometry is <c>#x,y,width,height</c> for a rectangle, or path markup whose pieces are separated by spaces.
/// </summary>
internal static partial class PresentationUIGlyphs
{
    /// <summary>The identifier of the glyph of the copy button.</summary>
    internal const string CopyId = "PUIDocumentViewerCopyButton";

    /// <summary>The identifier of the glyph of the button that increases the zoom.</summary>
    internal const string ZoomInId = "PUIDocumentViewerZoomInButton";

    /// <summary>The identifier of the glyph of the button that decreases the zoom.</summary>
    internal const string ZoomOutId = "PUIDocumentViewerZoomOutButton";

    /// <summary>The identifier of the glyph of the print button.</summary>
    internal const string PrintId = "PUIDocumentViewerPrintButton";

    /// <summary>The identifier of the glyph of the button that shows the pages at their actual size.</summary>
    internal const string ActualSizeId = "PUIDocumentViewerActualSizeButton";

    /// <summary>The identifier of the glyph of the button that fits the page width.</summary>
    internal const string PageWidthId = "PUIDocumentViewerPageWidthButton";

    /// <summary>The identifier of the glyph of the button that fits a whole page.</summary>
    internal const string WholePageId = "PUIDocumentViewerWholePageButton";

    /// <summary>The identifier of the glyph of the button that fits two pages.</summary>
    internal const string TwoPagesId = "PUIDocumentViewerTwoPagesButton";

    /// <summary>The identifier of the glyph of the thumbnails button.</summary>
    internal const string ThumbnailId = "PUIDocumentViewerThumbnailButton";

    /// <summary>The marker of a solid brush.</summary>
    private const char SolidMarker = 's';

    /// <summary>The marker of a linear gradient brush.</summary>
    private const char LinearMarker = 'l';

    /// <summary>The marker of a radial gradient brush.</summary>
    private const char RadialMarker = 'r';

    /// <summary>The marker of a pen.</summary>
    private const char PenMarker = 'p';

    /// <summary>The marker of a rectangle geometry.</summary>
    private const char RectangleMarker = '#';

    /// <summary>The token that opens a drawing group, which may continue with its opacity.</summary>
    private const char GroupMarker = 'g';

    /// <summary>The token that closes a drawing group.</summary>
    private const string EndGroup = "e";

    /// <summary>The token that starts a geometry drawing.</summary>
    private const string DrawingMarker = "d";

    /// <summary>The index of the brush among the fields of a pen.</summary>
    private const int PenBrushField = 0;

    /// <summary>The index of the thickness among the fields of a pen.</summary>
    private const int PenThicknessField = 1;

    /// <summary>The index of the start cap among the fields of a pen.</summary>
    private const int PenStartCapField = 2;

    /// <summary>The index of the end cap among the fields of a pen.</summary>
    private const int PenEndCapField = 3;

    /// <summary>The index of the dash cap among the fields of a pen.</summary>
    private const int PenDashCapField = 4;

    /// <summary>The index of the line join among the fields of a pen.</summary>
    private const int PenJoinField = 5;

    /// <summary>The index of the miter limit among the fields of a pen.</summary>
    private const int PenMiterField = 6;

    /// <summary>The offset of the brush token behind the marker of a drawing.</summary>
    private const int BrushOffset = 1;

    /// <summary>The offset of the pen token behind the marker of a drawing.</summary>
    private const int PenOffset = 2;

    /// <summary>The offset of the first geometry token behind the marker of a drawing.</summary>
    private const int GeometryOffset = 3;

    /// <summary>The number of coordinates of the start and the end of a linear gradient.</summary>
    private const int LinearCoordinates = 4;

    /// <summary>The number of values of the center, radii and origin of a radial gradient.</summary>
    private const int RadialValues = 6;

    /// <summary>The offset of the radius in the values of a radial gradient.</summary>
    private const int RadiusOffset = 2;

    /// <summary>The offset of the gradient origin in the values of a radial gradient.</summary>
    private const int OriginOffset = 4;

    /// <summary>The offset of the end point in the coordinates of a linear gradient.</summary>
    private const int EndOffset = 2;

    /// <summary>The characters that separate the tokens.</summary>
    private static readonly char[] Separators = [' ', '\n', '\r', '\t'];

    /// <summary>Creates the drawing brush of a glyph.</summary>
    /// <param name="id">The identifier of the glyph, such as <see cref="CopyId"/>.</param>
    /// <returns>The frozen brush.</returns>
    internal static DrawingBrush CreateBrush(string id) => Parse(GetData(id));

    /// <summary>Gets the text of a glyph.</summary>
    /// <param name="id">The identifier of the glyph.</param>
    /// <returns>The text.</returns>
    private static string GetData(string id) => id switch
    {
        CopyId => CopyData,
        ZoomInId => ZoomInData,
        ZoomOutId => ZoomOutData,
        PrintId => PrintData,
        ActualSizeId => ActualSizeData,
        PageWidthId => PageWidthData,
        WholePageId => WholePageData,
        TwoPagesId => TwoPagesData,
        ThumbnailId => ThumbnailData,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "No such glyph."),
    };

    /// <summary>Builds a drawing brush from the text of a glyph.</summary>
    /// <param name="data">The text.</param>
    /// <returns>The frozen brush.</returns>
    private static DrawingBrush Parse(string data)
    {
        var tokens = data.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var open = new Stack<DrawingGroup>();
        DrawingGroup? root = null;
        var index = 0;
        while (index < tokens.Length)
        {
            var token = tokens[index];
            if (token == DrawingMarker)
            {
                index = ReadDrawing(tokens, index, open.Peek());
            }
            else if (token == EndGroup)
            {
                root = open.Pop();
                index++;
            }
            else
            {
                var group = new DrawingGroup();
                if (token.Length > 1)
                {
                    group.Opacity = ParseNumber(token.AsSpan(1));
                }

                if (open.Count > 0)
                {
                    open.Peek().Children.Add(group);
                }

                open.Push(group);
                index++;
            }
        }

        root!.Freeze();
        var brush = new DrawingBrush(root);
        brush.Freeze();
        return brush;
    }

    /// <summary>Reads a geometry drawing and adds it to a group.</summary>
    /// <param name="tokens">The tokens of the glyph.</param>
    /// <param name="start">The index of the marker of the drawing.</param>
    /// <param name="group">The group to add the drawing to.</param>
    /// <returns>The index of the token behind the drawing.</returns>
    private static int ReadDrawing(string[] tokens, int start, DrawingGroup group)
    {
        var geometryStart = start + GeometryOffset;
        var end = geometryStart;
        while (end < tokens.Length && tokens[end] != DrawingMarker && tokens[end] != EndGroup && tokens[end][0] != GroupMarker)
        {
            end++;
        }

        var geometry = CreateGeometry(string.Join(' ', tokens, geometryStart, end - geometryStart));
        group.Children.Add(new GeometryDrawing(ParseBrush(tokens[start + BrushOffset]), CreatePen(tokens[start + PenOffset]), geometry));
        return end;
    }

    /// <summary>Creates a frozen geometry.</summary>
    /// <param name="text">A rectangle or path markup.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string text)
    {
        Geometry geometry = text[0] == RectangleMarker ? new RectangleGeometry(Rect.Parse(text[1..])) : Geometry.Parse(text);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Parses a frozen brush.</summary>
    /// <param name="token">The brush token.</param>
    /// <returns>The brush, or null for no brush.</returns>
    private static Brush? ParseBrush(string token)
    {
        Brush? brush = token[0] switch
        {
            SolidMarker => new SolidColorBrush(ParseColor(token[1..])),
            LinearMarker => CreateLinear(token[1..]),
            RadialMarker => CreateRadial(token[1..]),
            _ => null,
        };
        brush?.Freeze();
        return brush;
    }

    /// <summary>Creates a linear gradient brush.</summary>
    /// <param name="payload">The coordinates and the stops.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateLinear(string payload)
    {
        var parts = payload.Split('/');
        var values = ParseNumbers(parts[0]);
        var brush = new LinearGradientBrush
        {
            StartPoint = new(values[0], values[1]),
            EndPoint = new(values[EndOffset], values[LinearCoordinates - 1]),
        };
        AddStops(brush, parts);
        return brush;
    }

    /// <summary>Creates a radial gradient brush.</summary>
    /// <param name="payload">The center, radii, origin and stops.</param>
    /// <returns>The brush.</returns>
    private static RadialGradientBrush CreateRadial(string payload)
    {
        var parts = payload.Split('/');
        var values = ParseNumbers(parts[0]);
        var brush = new RadialGradientBrush
        {
            Center = new(values[0], values[1]),
            RadiusX = values[RadiusOffset],
            RadiusY = values[RadiusOffset + 1],
            GradientOrigin = new(values[OriginOffset], values[RadialValues - 1]),
        };
        AddStops(brush, parts);
        return brush;
    }

    /// <summary>Adds the stops of a gradient: every part behind the first is an offset and a color.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="parts">The parts of the payload.</param>
    private static void AddStops(GradientBrush brush, string[] parts)
    {
        for (var i = 1; i < parts.Length; i++)
        {
            var separator = parts[i].IndexOf(':', StringComparison.Ordinal);
            brush.GradientStops.Add(new(ParseColor(parts[i][(separator + 1)..]), ParseNumber(parts[i].AsSpan(0, separator))));
        }
    }

    /// <summary>Creates a frozen pen.</summary>
    /// <param name="token">The pen token.</param>
    /// <returns>The pen, or null for no pen.</returns>
    private static Pen? CreatePen(string token)
    {
        if (token[0] != PenMarker)
        {
            return null;
        }

        var fields = token[1..].Split(';');
        var pen = new Pen(ParseBrush($"s{fields[PenBrushField]}"), ParseNumber(fields[PenThicknessField]))
        {
            StartLineCap = Enum.Parse<PenLineCap>(fields[PenStartCapField]),
            EndLineCap = Enum.Parse<PenLineCap>(fields[PenEndCapField]),
            DashCap = Enum.Parse<PenLineCap>(fields[PenDashCapField]),
            LineJoin = Enum.Parse<PenLineJoin>(fields[PenJoinField]),
            MiterLimit = ParseNumber(fields[PenMiterField]),
        };
        pen.Freeze();
        return pen;
    }

    /// <summary>Converts a color of a glyph from its notation as a hexadecimal number behind a number sign.</summary>
    /// <param name="text">The notation of the color.</param>
    /// <returns>The color of the glyph.</returns>
    private static Color ParseColor(string text) => (Color)ColorConverter.ConvertFromString(text)!;

    /// <summary>Parses a list of numbers separated by commas.</summary>
    /// <param name="text">The numbers.</param>
    /// <returns>The values.</returns>
    private static double[] ParseNumbers(string text)
    {
        var parts = text.Split(',');
        var values = new double[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            values[i] = ParseNumber(parts[i]);
        }

        return values;
    }

    /// <summary>Parses a number of a glyph, which is written with a point as its decimal separator.</summary>
    /// <param name="text">The number.</param>
    /// <returns>The value.</returns>
    private static double ParseNumber(ReadOnlySpan<char> text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
