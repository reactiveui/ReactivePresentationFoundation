// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation;

namespace System.Windows.Xps.Serialization;

/// <content>Turns drawing commands and retained drawings into markup.</content>
internal sealed partial class XpsVisualWriter
{
    /// <summary>Gets the canvas state a command pushes.</summary>
    /// <param name="command">The command.</param>
    /// <param name="bounds">The bounds of the content.</param>
    /// <returns>The state, or null for a command that pushes none.</returns>
    private static CanvasState? ScopeOf(DrawCommand command, Rect bounds) => command switch
    {
        ClipDrawCommand clip => new(null, clip.Geometry ?? new RectangleGeometry(clip.Rect), 1, null, bounds),
        TransformDrawCommand transform => new(transform.Transform is { Value: { IsIdentity: false } matrix } ? matrix : null, null, 1, null, bounds),
        OpacityDrawCommand opacity => new(null, null, opacity.Opacity, null, bounds),
        OpacityMaskDrawCommand mask => new(null, null, 1, mask.OpacityMask, bounds),

        // A legacy bitmap effect does nothing, as in WPF; its scope stays so the matching pop keeps its meaning.
        EffectDrawCommand => new(null, null, 1, null, bounds),
        _ => null,
    };

    /// <summary>Writes a list of drawing commands. A command that pushes state starts a canvas, which the matching pop ends.</summary>
    /// <param name="commands">The commands.</param>
    /// <param name="bounds">The bounds of the content, which a relative opacity mask is mapped to.</param>
    private void WriteCommands(IReadOnlyList<DrawCommand> commands, Rect bounds)
    {
        var scopes = 0;
        foreach (var command in commands)
        {
            if (command is PopDrawCommand)
            {
                // A pop without a push is ignored, as an unbalanced end element would break the markup.
                var ended = Math.Min(scopes, 1);
                EndElements(ended);
                scopes -= ended;
            }
            else if (ScopeOf(command, bounds) is { } scope)
            {
                // A scope always takes a canvas, also one that changes nothing, so its pop has an element to end.
                scopes += BeginCanvas(scope);
            }
            else
            {
                WriteShape(command);
            }
        }

        EndElements(scopes);
    }

    /// <summary>Writes a command that draws.</summary>
    /// <param name="command">The command.</param>
    private void WriteShape(DrawCommand command)
    {
        if (command is RectangleDrawCommand rectangle)
        {
            WritePath(new RectangleGeometry(rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY), rectangle.Brush, rectangle.Pen);
        }
        else if (command is GeometryDrawCommand { GlyphRun: { } run } glyphCommand)
        {
            WriteGlyphRun(run, glyphCommand.Brush, glyphCommand.Geometry);
        }
        else if (command is GeometryDrawCommand geometry)
        {
            WritePath(geometry.Geometry, geometry.Brush, geometry.Pen);
        }
        else if (command is TextDrawCommand or FormattedTextDrawCommand)
        {
            WriteTextCommand(command);
        }
        else if (command is ImageDrawCommand image)
        {
            WriteImage(image.ImageSource, image.Rect);
        }
        else
        {
            WriteEmbedded(command);
        }
    }

    /// <summary>Writes a command that embeds other content: a visual, a retained drawing, video or a three-dimensional scene.</summary>
    /// <param name="command">The command.</param>
    private void WriteEmbedded(DrawCommand command)
    {
        if (command is VisualDrawCommand embedded)
        {
            WriteVisual(embedded.Visual);
        }
        else if (command is DrawingResourceDrawCommand resource)
        {
            WriteDrawing(resource.Drawing);
        }
        else if (command is VideoDrawCommand or ViewportDrawCommand)
        {
            WriteRasterizedCommand(command);
        }
    }

    /// <summary>Writes a retained drawing.</summary>
    /// <param name="drawing">The drawing, or null.</param>
    private void WriteDrawing(Media.Drawing? drawing)
    {
        if (drawing is DrawingGroup group)
        {
            WriteDrawingGroup(group);
        }
        else if (drawing is GeometryDrawing geometry)
        {
            WritePath(geometry.Geometry, geometry.Brush, geometry.Pen);
        }
        else if (drawing is ImageDrawing image)
        {
            WriteImage(image.ImageSource, image.Rect);
        }
        else if (drawing is GlyphRunDrawing { GlyphRun: { } run } glyphs)
        {
            WriteGlyphRun(run, glyphs.ForegroundBrush, null);
        }
        else if (drawing is VideoDrawing { Player: { } player } video)
        {
            WriteRasterizedCommand(new VideoDrawCommand(player, video.Rect));
        }
    }

    /// <summary>Writes a drawing group, inside a canvas when the group carries state.</summary>
    /// <param name="group">The group.</param>
    private void WriteDrawingGroup(DrawingGroup group)
    {
        if (group.Opacity <= 0)
        {
            return;
        }

        var state = new CanvasState(
            group.Transform is { Value: { IsIdentity: false } matrix } ? matrix : null,
            group.ClipGeometry,
            group.Opacity,
            group.OpacityMask,
            group.Bounds);
        var canvases = state.IsDefault ? 0 : BeginCanvas(state);
        foreach (var child in group.Children)
        {
            WriteDrawing(child);
        }

        EndElements(canvases);
    }

    /// <summary>Writes an image into a rectangle: a bitmap as a path filled with the image, a drawing image as its drawing.</summary>
    /// <param name="source">The image, or null.</param>
    /// <param name="rect">The rectangle the image fills.</param>
    private void WriteImage(ImageSource? source, Rect rect)
    {
        if (!XpsMarkupText.IsRenderable(rect) || rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        if (source is BitmapSource bitmap)
        {
            WritePath(new RectangleGeometry(rect), new ImageBrush(bitmap) { Stretch = Stretch.Fill }, null);
        }
        else if (source is DrawingImage { Drawing: { } drawing } && XpsMarkupText.IsRenderable(drawing.Bounds))
        {
            WriteScaledDrawing(drawing, rect);
        }
    }

    /// <summary>Writes a drawing scaled from its own bounds into a rectangle.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="rect">The rectangle the drawing fills.</param>
    private void WriteScaledDrawing(Media.Drawing drawing, Rect rect)
    {
        var bounds = drawing.Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var matrix = Matrix.Identity;
        matrix.Translate(-bounds.X, -bounds.Y);
        matrix.Scale(rect.Width / bounds.Width, rect.Height / bounds.Height);
        matrix.Translate(rect.X, rect.Y);
        var canvases = BeginCanvas(new(matrix, null, 1, null, bounds));
        WriteDrawing(drawing);
        EndElements(canvases);
    }
}
