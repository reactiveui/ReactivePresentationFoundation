// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how a stroke draws itself: a highlighter at half opacity, and a selected stroke as an outline.</summary>
public sealed class InkStrokeDrawingTests
{
    /// <summary>The end of the stroke that is drawn.</summary>
    private const double End = 40;

    /// <summary>The width and height of the tip.</summary>
    private const double Tip = 6;

    /// <summary>The alpha of the colour of the highlighter.</summary>
    private const byte FaintAlpha = 32;

    /// <summary>The red channel of the colour of the highlighter.</summary>
    private const byte RedChannel = 200;

    /// <summary>The green channel of the colour of the highlighter.</summary>
    private const byte GreenChannel = 100;

    /// <summary>The blue channel of the colour of the highlighter.</summary>
    private const byte BlueChannel = 50;

    /// <summary>The opacity of a highlighter.</summary>
    private const double HighlighterOpacity = 0.5;

    /// <summary>The number of drawings of an outline: the coloured pass and the white pass.</summary>
    private const int OutlineDrawings = 2;

    /// <summary>A highlighter stroke is drawn inside a group at half opacity and with an opaque colour, whatever the alpha of its colour.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHighlighterIsDrawnAtHalfOpacity()
    {
        var stroke = CreateStroke();
        stroke.DrawingAttributes.IsHighlighter = true;
        stroke.DrawingAttributes.Color = Color.FromArgb(FaintAlpha, RedChannel, GreenChannel, BlueChannel);
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            stroke.Draw(context);
        }

        var opacities = new List<double>();
        var colors = new List<Color>();
        Collect(group, opacities, colors);

        await Assert.That(opacities).Contains(HighlighterOpacity);
        await Assert.That(colors.Count).IsEqualTo(1);
        await Assert.That(colors[0].A).IsEqualTo(byte.MaxValue);
        await Assert.That(colors[0].R).IsEqualTo(RedChannel);
    }

    /// <summary>A stroke that is not a highlighter is drawn without a group that changes the opacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnOrdinaryStrokeIsDrawnSolid()
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            CreateStroke().Draw(context);
        }

        var opacities = new List<double>();
        var colors = new List<Color>();
        Collect(group, opacities, colors);

        await Assert.That(opacities).DoesNotContain(HighlighterOpacity);
        await Assert.That(colors.Count).IsEqualTo(1);
    }

    /// <summary>A selected stroke is drawn as an outline of two passes, the colour of the stroke and white, and an unselected one in a single pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASelectedStrokeIsDrawnAsAnOutline()
    {
        var stroke = CreateStroke();
        var solid = DrawInternal(stroke, false);
        var hollow = DrawInternal(stroke, true);

        var solidColors = new List<Color>();
        Collect(solid, [], solidColors);
        var hollowColors = new List<Color>();
        Collect(hollow, [], hollowColors);

        await Assert.That(solidColors.Count).IsEqualTo(1);
        await Assert.That(hollowColors.Count).IsEqualTo(OutlineDrawings);
        await Assert.That(hollowColors[0]).IsEqualTo(stroke.DrawingAttributes.Color);
        await Assert.That(hollowColors[1]).IsEqualTo(Colors.White);
    }

    /// <summary>Draws a stroke with the internal drawing that can draw an outline.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="hollow">Whether to draw an outline.</param>
    /// <returns>The drawing.</returns>
    private static DrawingGroup DrawInternal(Stroke stroke, bool hollow)
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            _ = typeof(Stroke).GetMethod(nameof(DrawInternal), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(stroke, [context, stroke.DrawingAttributes, hollow]);
        }

        return group;
    }

    /// <summary>Collects the opacities of the groups and the colours of the geometry fills of a drawing.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="opacities">The opacities of the groups.</param>
    /// <param name="colors">The colours of the fills.</param>
    private static void Collect(Drawing drawing, List<double> opacities, List<Color> colors)
    {
        if (drawing is GeometryDrawing { Brush: SolidColorBrush brush })
        {
            colors.Add(brush.Color);
            return;
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        opacities.Add(group.Opacity);
        foreach (var child in group.Children)
        {
            Collect(child, opacities, colors);
        }
    }

    /// <summary>Creates a short stroke.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke() => new(new StylusPointCollection([new Point(0, 0), new Point(End, End)]), new DrawingAttributes { Width = Tip, Height = Tip });
}
