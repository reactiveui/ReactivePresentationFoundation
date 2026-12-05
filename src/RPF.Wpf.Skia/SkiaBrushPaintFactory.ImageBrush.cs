// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Maps raster image content into bounded tile textures.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>The maximum tile edge; larger viewports use a lower resolution texture.</summary>
    private const int MaximumTileEdge = 2048;

    /// <summary>The fraction of unused space before centered image content.</summary>
    private const double CenterAlignment = 0.5;

    /// <summary>The maximum decoded source pixel count (64 MiB at RGBA8888).</summary>
    private const long MaximumSourcePixels = 16 * 1024 * 1024;

    /// <summary>Caches decoded images weakly by frozen source identity; native handles are finalized with their entries.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ImageSource, SKImage> BrushImages = new();

    /// <summary>Creates a raster shader using viewbox, viewport and brush transforms.</summary>
    /// <param name="brush">The live image brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateImageBrush(ImageBrush brush, Rect bounds)
    {
        var source = brush.ImageSource;
        if (source is null)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        return source is DrawingImage vector
            ? CreateDrawingTileBrush(brush, vector.Drawing, bounds)
            : CreateRasterImageBrush(brush, source, bounds);
    }

    /// <summary>Maps supported bitmap content into a bounded tile.</summary>
    /// <param name="brush">The live brush.</param>
    /// <param name="source">The nonnull image source.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateRasterImageBrush(ImageBrush brush, ImageSource source, Rect bounds)
    {
        if (!IsRasterBrushSource(source))
        {
            throw new NotSupportedException($"ImageBrush cannot render {source.GetType().Name}; only bitmap and DrawingImage sources are supported.");
        }

        var viewbox = ImageBrushRect(brush.Viewbox, brush.ViewboxUnits, new(0, 0, source.Width, source.Height));
        var viewport = ImageBrushRect(brush.Viewport, brush.ViewportUnits, bounds);
        if (!UsableImageRect(viewbox) || !UsableImageRect(viewport) || source.Width <= 0 || source.Height <= 0)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var mapping = new TileMapping(viewbox, viewport, bounds);
        if (TryCreateCachedRasterPaint(brush, source, in mapping) is { } cachedPaint)
        {
            return cachedPaint;
        }

        using var ownedImage = SkiaBitmapSourceFactory.CanCache(source) ? null : DecodeBrushImage(source);
        var image = ownedImage ?? BrushImages.GetValue(source, DecodeBrushImage);
        var resolution = Math.Min(1, MaximumTileEdge / Math.Max(viewport.Width, viewport.Height));
        var width = Math.Clamp((int)Math.Ceiling(viewport.Width * resolution), 1, MaximumTileEdge);
        var height = Math.Clamp((int)Math.Ceiling(viewport.Height * resolution), 1, MaximumTileEdge);
        var pixels = (long)width * height;
        if (pixels > MaximumDrawingTilePixels - _activeDrawingTilePixels)
        {
            throw new NotSupportedException("Nested tile brushes cannot exceed 16,777,216 live pixels.");
        }

        _activeDrawingTilePixels += pixels;
        try
        {
            return PaintRasterTile(new(width, height), image, brush, in mapping, source, IsRasterTileCacheable(brush, source));
        }
        finally
        {
            _activeDrawingTilePixels -= pixels;
        }
    }

    /// <summary>Creates the paint of a raster brush from its kept tile.</summary>
    /// <param name="brush">The image brush.</param>
    /// <param name="source">The bitmap.</param>
    /// <param name="mapping">The source rectangle, the target rectangle and the painted bounds.</param>
    /// <returns>The owned paint, or null when the tile has to be painted.</returns>
    private static SKPaint? TryCreateCachedRasterPaint(ImageBrush brush, ImageSource source, in TileMapping mapping) =>
        IsRasterTileCacheable(brush, source) && TryGetCachedTile(brush, mapping.Viewbox, mapping.Viewport, source, 0) is { } cached
            ? cached.GetPaint(brush, mapping.Bounds, mapping.Viewport).CreateOwnedPaint()
            : null;

    /// <summary>Finds the kept tile that serves a raster image brush, without decoding or painting.</summary>
    /// <param name="brush">The image brush.</param>
    /// <param name="source">The nonnull bitmap source.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="viewport">Receives the target rectangle.</param>
    /// <returns>The kept entry, or null when the tile has to be painted.</returns>
    private static CachedTile? FindKeptRasterTile(ImageBrush brush, ImageSource source, Rect bounds, out Rect viewport)
    {
        viewport = ImageBrushRect(brush.Viewport, brush.ViewportUnits, bounds);
        if (!IsRasterBrushSource(source) || !IsRasterTileCacheable(brush, source) || source.Width <= 0 || source.Height <= 0)
        {
            return null;
        }

        var viewbox = ImageBrushRect(brush.Viewbox, brush.ViewboxUnits, new(0, 0, source.Width, source.Height));
        return UsableImageRect(viewbox) && UsableImageRect(viewport) ? TryGetCachedTile(brush, viewbox, viewport, source, 0) : null;
    }

    /// <summary>Paints a raster tile and creates its paint, handing the tile to the cache when it may be kept.</summary>
    /// <param name="size">The tile size in pixels.</param>
    /// <param name="image">The borrowed decoded source.</param>
    /// <param name="brush">The image brush.</param>
    /// <param name="mapping">The source rectangle, the target rectangle and the painted bounds.</param>
    /// <param name="source">The source dimensions.</param>
    /// <param name="cacheable">Whether the tile is kept for the next frame.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint PaintRasterTile(SKSizeI size, SKImage image, ImageBrush brush, in TileMapping mapping, ImageSource source, bool cacheable)
    {
        SKBitmap? tile = new(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        try
        {
            DrawImageBrushTile(tile, image, brush, mapping.Viewbox, mapping.Viewport, source);
            CountRasterTileRender();
            if (!cacheable)
            {
                return CreateImageBrushPaint(tile, brush, mapping.Bounds, mapping.Viewport);
            }

            var kept = tile;
            tile = null;
            CacheTile(brush, kept, mapping.Viewbox, mapping.Viewport, source, 0, new(0, 0, source.Width, source.Height));
            return CreateImageBrushPaint(kept, brush, mapping.Bounds, mapping.Viewport);
        }
        finally
        {
            tile?.Dispose();
        }
    }

    /// <summary>Identifies supported raster brush sources.</summary>
    /// <param name="source">The live source.</param>
    /// <returns>Whether the source can be decoded as raster pixels.</returns>
    private static bool IsRasterBrushSource(ImageSource source) => source is System.Windows.Media.Imaging.BitmapSource or RPF.Presentation.RgbaBitmapSource;

    /// <summary>Draws the mapped source into a bounded tile.</summary>
    /// <param name="tile">The destination tile.</param>
    /// <param name="image">The borrowed decoded source.</param>
    /// <param name="brush">The image brush.</param>
    /// <param name="viewbox">The source viewbox.</param>
    /// <param name="viewport">The destination viewport.</param>
    /// <param name="source">The source dimensions.</param>
    private static void DrawImageBrushTile(SKBitmap tile, SKImage image, ImageBrush brush, Rect viewbox, Rect viewport, ImageSource source)
    {
        using var canvas = new SKCanvas(tile);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale((float)(tile.Width / viewport.Width), (float)(tile.Height / viewport.Height));
        canvas.ClipRect(new(0, 0, (float)viewport.Width, (float)viewport.Height));
        var (scaleX, scaleY) = ImageBrushScale(brush.Stretch, viewport.Width / viewbox.Width, viewport.Height / viewbox.Height);
        var contentWidth = viewbox.Width * scaleX;
        var contentHeight = viewbox.Height * scaleY;
        var alignmentX = brush.AlignmentX switch
        {
            AlignmentX.Left => 0,
            AlignmentX.Right => 1,
            _ => CenterAlignment,
        };
        var alignmentY = brush.AlignmentY switch
        {
            AlignmentY.Top => 0,
            AlignmentY.Bottom => 1,
            _ => CenterAlignment,
        };
        var x = (viewport.Width - contentWidth) * alignmentX;
        var y = (viewport.Height - contentHeight) * alignmentY;
        canvas.ClipRect(new((float)x, (float)y, (float)(x + contentWidth), (float)(y + contentHeight)));

        // Draw the entire source under a viewbox clip, preserving transparent out-of-source areas.
        var left = x - (viewbox.X * scaleX);
        var top = y - (viewbox.Y * scaleY);
        canvas.DrawImage(image, new SKRect((float)left, (float)top, (float)(left + (source.Width * scaleX)), (float)(top + (source.Height * scaleY))), new SKSamplingOptions(SKFilterMode.Linear));
    }

    /// <summary>Applies the requested stretch to the viewport scales.</summary>
    /// <param name="stretch">The stretch mode.</param>
    /// <param name="scaleX">The horizontal fill scale.</param>
    /// <param name="scaleY">The vertical fill scale.</param>
    /// <returns>The horizontal and vertical content scales.</returns>
    private static (double ScaleX, double ScaleY) ImageBrushScale(Stretch stretch, double scaleX, double scaleY) => stretch switch
    {
        Stretch.None => (1, 1),
        Stretch.Uniform => (Math.Min(scaleX, scaleY), Math.Min(scaleX, scaleY)),
        Stretch.UniformToFill => (Math.Max(scaleX, scaleY), Math.Max(scaleX, scaleY)),
        Stretch.Fill => (scaleX, scaleY),
        _ => throw new ArgumentOutOfRangeException(nameof(stretch)),
    };

    /// <summary>Creates a tiled paint with the brush placement and transforms.</summary>
    /// <param name="tile">The rasterized tile.</param>
    /// <param name="brush">The image brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="viewport">The destination viewport.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateImageBrushPaint(SKBitmap tile, TileBrush brush, Rect bounds, Rect viewport)
    {
        var key = CreatePaintKey(tile, brush, bounds, viewport);
        using var shader = SKShader.CreateBitmap(tile, key.TileX, key.TileY);
        using var transformed = shader.WithLocalMatrix(key.Matrix);
        return new SKPaint { Color = SKColors.White.WithAlpha(key.Alpha), IsAntialias = key.Antialias, Shader = transformed };
    }

    /// <summary>Collects what a paint around a tile depends on.</summary>
    /// <param name="tile">The rasterized tile.</param>
    /// <param name="brush">The image brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="viewport">The destination viewport.</param>
    /// <returns>The shader matrix, opacity, tile modes and antialias hint.</returns>
    private static PaintKey CreatePaintKey(SKBitmap tile, TileBrush brush, Rect bounds, Rect viewport)
    {
        var tileX = brush.TileMode switch
        {
            System.Windows.Media.TileMode.None => SKShaderTileMode.Decal,
            System.Windows.Media.TileMode.FlipX or System.Windows.Media.TileMode.FlipXY => SKShaderTileMode.Mirror,
            _ => SKShaderTileMode.Repeat,
        };
        var tileY = brush.TileMode switch
        {
            System.Windows.Media.TileMode.None => SKShaderTileMode.Decal,
            System.Windows.Media.TileMode.FlipY or System.Windows.Media.TileMode.FlipXY => SKShaderTileMode.Mirror,
            _ => SKShaderTileMode.Repeat,
        };
        var placement = new SKMatrix
        {
            ScaleX = (float)(viewport.Width / tile.Width),
            ScaleY = (float)(viewport.Height / tile.Height),
            TransX = (float)viewport.X,
            TransY = (float)viewport.Y,
            Persp2 = 1,
        };
        return new(SKMatrix.Concat(BrushMatrix(brush, bounds), placement), ToChannelByte(brush.Opacity), tileX, tileY, SkiaHintState.Antialias);
    }

    /// <summary>Maps relative rectangles against their content bounds.</summary>
    /// <param name="rect">The requested rectangle.</param>
    /// <param name="units">The coordinate units.</param>
    /// <param name="bounds">The reference bounds.</param>
    /// <returns>The absolute rectangle.</returns>
    private static Rect ImageBrushRect(Rect rect, BrushMappingMode units, Rect bounds)
    {
        if (rect.IsEmpty || (units != BrushMappingMode.Absolute && bounds.IsEmpty))
        {
            return Rect.Empty;
        }

        return units == BrushMappingMode.Absolute
            ? rect
            : new(bounds.X + (rect.X * bounds.Width), bounds.Y + (rect.Y * bounds.Height), rect.Width * bounds.Width, rect.Height * bounds.Height);
    }

    /// <summary>Rejects empty or unrepresentable native coordinates.</summary>
    /// <param name="rect">The mapped rectangle.</param>
    /// <returns>Whether the rectangle is drawable.</returns>
    private static bool UsableImageRect(Rect rect) => !rect.IsEmpty && rect.Width > 0 && rect.Height > 0 &&
        float.IsFinite((float)rect.X) && float.IsFinite((float)rect.Y) && float.IsFinite((float)rect.Right) && float.IsFinite((float)rect.Bottom);

    /// <summary>Decodes a source after enforcing a bounded native allocation.</summary>
    /// <param name="source">The raster source.</param>
    /// <returns>The owned native image.</returns>
    private static SKImage DecodeBrushImage(ImageSource source)
    {
        if (source is RPF.Presentation.RgbaBitmapSource rgba)
        {
            CheckBrushImageSize(rgba.PixelWidth, rgba.PixelHeight);
            using var bitmap = new SKBitmap(new SKImageInfo(rgba.PixelWidth, rgba.PixelHeight, SKColorType.Rgba8888, SKAlphaType.Unpremul), rgba.RowBytes);
            rgba.CopyPixels(bitmap.GetPixelSpan());
            bitmap.SetImmutable();
            return SKImage.FromBitmap(bitmap) ?? throw new InvalidOperationException("The RGBA pixels cannot be uploaded.");
        }

        var bitmapSource = (System.Windows.Media.Imaging.BitmapSource)source;
        if (((RPF.Presentation.IBgraBitmapPixels)bitmapSource).HasBgra32Pixels)
        {
            CheckBrushImageSize(bitmapSource.PixelWidth, bitmapSource.PixelHeight);
            return SkiaBitmapSourceFactory.CreateBgraImage(bitmapSource);
        }

        using var data = SKData.CreateCopy(bitmapSource.GetEncodedBytes());
        using var codec = SKCodec.Create(data);
        CheckBrushImageSize(codec.Info.Width, codec.Info.Height);
        using var decoded = SKBitmap.Decode(codec) ?? throw new FormatException("The bitmap pixels cannot be decoded.");
        return SKImage.FromBitmap(decoded) ?? throw new FormatException("The bitmap pixels cannot be uploaded.");
    }

    /// <summary>Enforces the decoded source budget before allocating pixel storage.</summary>
    /// <param name="width">The source width.</param>
    /// <param name="height">The source height.</param>
    private static void CheckBrushImageSize(int width, int height)
    {
        if (width > 0 && height > 0 && (long)width * height <= MaximumSourcePixels)
        {
            return;
        }

        throw new NotSupportedException("ImageBrush raster sources must contain at most 16,777,216 pixels.");
    }
}
