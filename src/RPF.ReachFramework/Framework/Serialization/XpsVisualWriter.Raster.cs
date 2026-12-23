// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/VisualTreeFlattener.cs.
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Xps.Serialization;

/// <content>
/// Writes content that fixed page markup cannot express as an image at the print resolution: visuals with an effect, video, three-dimensional
/// scenes and text of a font that must not be embedded. Without a registered visual rasterizer none of this is rendered: an effect is left out,
/// video and three-dimensional scenes are not written and the text of a restricted font is written as outlines.
/// </content>
internal sealed partial class XpsVisualWriter
{
    /// <summary>The margin, in device independent units, around the ink of a glyph run that keeps anti-aliased edges inside the image.</summary>
    private const double GlyphImageMargin = 1;

    /// <summary>Writes a visual that has an effect, with its descendants, as one image.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="withCanvas">Whether the name, the link target and the edge mode of the visual are written as a canvas around the image.</param>
    /// <returns>True when the visual was written as an image or has nothing to draw; false when it has no effect or no rasterizer is registered.</returns>
    private bool TryWriteRasterizedVisual(Visual visual, bool withCanvas)
    {
        if (VisualTreeHelper.GetEffect(visual) is not { } effect || !XpsRasterizer.IsAvailable)
        {
            return false;
        }

        var bounds = Rect.Union(VisualTreeHelper.GetContentBounds(visual), VisualTreeHelper.GetDescendantBounds(visual));
        if (bounds.IsEmpty)
        {
            return true;
        }

        // The renderer applies the offset, the transform, the clip, the opacity, the mask and the effect of the visual, so the image
        // covers the effect output in the space of the parent and the canvas carries nothing but the identity of the visual.
        var matrix = VisualTreeHelper.GetTransform(visual)?.Value ?? Matrix.Identity;
        matrix.Translate(visual.Bounds.X, visual.Bounds.Y);
        var region = ClipToPage(Rect.Transform(effect.GetRenderBounds(bounds), matrix));
        if (region.IsEmpty)
        {
            return true;
        }

        var bitmap = XpsRasterizer.Render(region, _toPage, visual, static (context, source) => context.DrawVisual(source));
        if (bitmap is null)
        {
            return true;
        }

        var canvases = withCanvas ? BeginCanvasWithIdentity(visual, region) : 0;
        if (!withCanvas)
        {
            // Content written without a canvas is placed in the space of the visual itself, which has no offset.
            region.Offset(-visual.Bounds.X, -visual.Bounds.Y);
        }

        WriteRasterImage(bitmap, region);
        EndElements(canvases);
        return true;
    }

    /// <summary>Places only the pixels retained after WPF truncates the device extent.</summary>
    /// <param name="bitmap">The raster result.</param>
    /// <param name="region">The original local bounds.</param>
    private void WriteRasterImage(System.Windows.Media.Imaging.BitmapSource bitmap, Rect region)
    {
        const double deviceDpi = 96;
        var rect = new Rect(region.X, region.Y, bitmap.PixelWidth * deviceDpi / bitmap.DpiX, bitmap.PixelHeight * deviceDpi / bitmap.DpiY);
        WriteImage(bitmap, rect);
    }

    /// <summary>Cuts a region of the content to the page, as the transforms of the canvases that are open place it.</summary>
    /// <param name="region">The region in the space of the content that is written.</param>
    /// <returns>The part of the region on the page; the region itself inside the content of a brush that repeats as a tile, and when the page size is not known.</returns>
    private Rect ClipToPage(Rect region) => _repeatingBrushes > 0 ? region : XpsRasterizer.ClipToPage(region, _toPage, PageSize);

    /// <summary>Starts the canvas that carries the name, the link target and the edge mode of a visual, when it has any.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="bounds">The bounds of the content.</param>
    /// <returns>The number of canvases started.</returns>
    private int BeginCanvasWithIdentity(Visual visual, Rect bounds)
    {
        var state = WithIdentity(new(null, null, 1, null, bounds), visual);
        return state.IsDefault ? 0 : BeginCanvas(state);
    }

    /// <summary>Writes the current frame of video or the current image of a three-dimensional scene as an image.</summary>
    /// <param name="command">The video command or the viewport command.</param>
    private void WriteRasterizedCommand(DrawCommand command)
    {
        var rect = command switch
        {
            VideoDrawCommand video => video.GetRectangle(),
            ViewportDrawCommand viewport => viewport.Rect,
            _ => Rect.Empty,
        };
        rect = ClipToPage(rect);
        if (XpsRasterizer.Render(rect, _toPage, command, static (context, source) => context.Replay(source)) is not { } bitmap)
        {
            return;
        }

        WriteImage(bitmap, rect);
    }

    /// <summary>Writes a glyph run whose font must not be embedded: as an image of the text when a rasterizer is registered, otherwise as outlines.</summary>
    /// <param name="run">The glyph run.</param>
    /// <param name="fill">The brush of the text.</param>
    /// <param name="outline">The outlines of the run when they are known, or null to build them when they are needed.</param>
    private void WriteGlyphRunWithoutFont(GlyphRun run, Brush fill, Geometry? outline)
    {
        var region = new GlyphRunDrawing(fill, run).Bounds;
        if (!region.IsEmpty)
        {
            region.Inflate(GlyphImageMargin, GlyphImageMargin);
        }

        if (XpsRasterizer.IsAvailable && !region.IsEmpty)
        {
            region = ClipToPage(region);
            if (region.IsEmpty)
            {
                return;
            }
        }

        if (XpsRasterizer.Render(region, _toPage, (run, fill), static (context, source) => context.DrawGlyphRun(source.fill, source.run)) is { } bitmap)
        {
            WriteRasterImage(bitmap, region);
            return;
        }

        WritePath(outline ?? run.BuildGeometry(), fill, null);
    }
}
