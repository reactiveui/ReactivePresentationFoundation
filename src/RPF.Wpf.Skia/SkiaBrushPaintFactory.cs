// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Composes Skia paint resources from live WPF-compatible brush graphs.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>The sRGB transfer curve's linear segment divisor.</summary>
    private const float SrgbLinearDivisor = 12.92F;

    /// <summary>The nonlinear sRGB transfer offset.</summary>
    private const float SrgbTransferOffset = 0.055F;

    /// <summary>The nonlinear sRGB transfer scale.</summary>
    private const float SrgbTransferScale = 1.055F;

    /// <summary>The nonlinear sRGB transfer exponent.</summary>
    private const double SrgbTransferExponent = 2.4;

    /// <summary>The linear-light to sRGB transfer curve threshold.</summary>
    private const float LinearSrgbThreshold = 0.0031308F;

    /// <summary>The number of encoded segments used to approximate one linear-light stop interval.</summary>
    private const int LinearInterpolationSubdivisions = 256;

    /// <summary>The unit interval contributes one evaluated stop at each boundary.</summary>
    private const int BoundaryStopCount = 2;

    /// <summary>Creates a paint for one brush and target bounds.</summary>
    /// <param name="brush">The live paint graph.</param>
    /// <param name="bounds">The painted content bounds used by relative brush coordinates.</param>
    /// <returns>The owned Skia paint.</returns>
    internal static SKPaint Create(Brush brush, Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(brush);
        return brush switch
        {
            ImageBrush image => CreateImageBrush(image, bounds),
            DrawingBrush drawing => CreateDrawingBrush(drawing, bounds),
            BitmapCacheBrush bitmapCache => CreateBitmapCacheBrush(bitmapCache, bounds),
            VisualBrush visual => CreateVisualBrush(visual, bounds),
            SolidColorBrush solid => CreateSolid(solid.Color, solid.Opacity),
            LinearGradientBrush linear => CreateLinearGradient(linear, bounds),
            RadialGradientBrush radial => CreateRadialGradient(radial, bounds),
            _ => throw new NotSupportedException($"The {brush.GetType().Name} brush cannot be rendered."),
        };
    }

    /// <summary>Gets a paint for one brush and target bounds that the caller only reads; a kept tile hands out its shared paint, so a draw of an unchanged cached tile allocates nothing.</summary>
    /// <param name="brush">The live paint graph.</param>
    /// <param name="bounds">The painted content bounds used by relative brush coordinates.</param>
    /// <returns>The lease; dispose it after the draw.</returns>
    internal static SkiaBrushPaintLease Acquire(Brush brush, Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(brush);
        if (brush is SolidColorBrush solid && SkiaVisualRenderer.ActivePaints is { } pool)
        {
            return RentSolid(pool, solid);
        }

        if (brush is GradientBrush { IsFrozen: true } gradient)
        {
            return new(GetKeptGradientPaint(gradient, bounds), false);
        }

        return brush is TileBrush tile && FindKeptTile(tile, bounds, out var viewport) is { } kept
            ? new(kept.GetPaint(tile, bounds, viewport).Paint, false)
            : new(Create(brush, bounds), true);
    }

    /// <summary>Gets a paint that strokes with a pen's brush, thickness, cap, join and miter limit.</summary>
    /// <param name="pen">The pen, which has a brush and which Skia strokes without widening.</param>
    /// <param name="bounds">The painted content bounds used by relative brush coordinates.</param>
    /// <returns>The lease, whose paint the caller may change; dispose it after the draw.</returns>
    /// <remarks>A solid pen reuses a paint of the active renderer, so stroking it in a steady-state frame creates no native paint.</remarks>
    internal static SkiaBrushPaintLease AcquireStroke(Pen pen, Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(pen);
        var brush = pen.Brush ?? throw new ArgumentException("The pen has no brush.", nameof(pen));
        var lease = brush is SolidColorBrush solid && SkiaVisualRenderer.ActivePaints is { } pool
            ? RentSolid(pool, solid)
            : new(Create(brush, bounds), true);
        lease.Paint.Style = SKPaintStyle.Stroke;
        SkiaPenStyle.Apply(lease.Paint, pen);
        return lease;
    }

    /// <summary>Rents a reset paint of a renderer and gives it a solid brush's color, opacity and the current antialiasing.</summary>
    /// <param name="pool">The paint pool of the active renderer.</param>
    /// <param name="brush">The solid brush.</param>
    /// <returns>The lease that returns the paint to the pool.</returns>
    private static SkiaBrushPaintLease RentSolid(SkiaPaintPool pool, SolidColorBrush brush)
    {
        var paint = pool.Rent();
        paint.Color = ToSkiaColor(brush.Color, brush.Opacity);
        paint.IsAntialias = SkiaHintState.Antialias;
        return new(paint, pool);
    }

    /// <summary>Creates a solid paint while applying brush opacity to source alpha.</summary>
    /// <param name="color">The source color.</param>
    /// <param name="opacity">The brush opacity.</param>
    /// <returns>The owned Skia paint.</returns>
    private static SKPaint CreateSolid(Color color, double opacity) => new()
    {
        Color = ToSkiaColor(color, opacity),
        IsAntialias = SkiaHintState.Antialias,
    };

    /// <summary>Creates a linear-gradient shader with WPF mapping, spread, interpolation, and opacity semantics.</summary>
    /// <param name="brush">The gradient brush.</param>
    /// <param name="bounds">The painted content bounds.</param>
    /// <returns>The owned Skia paint.</returns>
    private static SKPaint CreateLinearGradient(LinearGradientBrush brush, Rect bounds)
    {
        var stops = ClipStops(SnapshotStops(brush), brush.ColorInterpolationMode);
        if (stops.Length == 0)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        if (stops.Length == 1)
        {
            return CreateSolid(stops[0].Color, brush.Opacity);
        }

        var start = MapPoint(brush.StartPoint, brush.MappingMode, bounds);
        var end = MapPoint(brush.EndPoint, brush.MappingMode, bounds);
        if (start == end)
        {
            return CreateSolid(stops[^1].Color, brush.Opacity);
        }

        var (colors, positions) = ShaderStops(brush, stops);
        using var shader = SKShader.CreateLinearGradient(start, end, colors, positions, TileMode(brush.SpreadMethod));
        var paint = new SKPaint
        {
            Color = SKColors.White,
            IsAntialias = SkiaHintState.Antialias,
        };
        using var transformed = shader.WithLocalMatrix(BrushMatrix(brush, bounds));
        paint.Shader = transformed;
        return paint;
    }

    /// <summary>Composes relative and absolute transforms in the brush's coordinate space.</summary>
    /// <param name="brush">The source brush.</param>
    /// <param name="bounds">The painted content bounds.</param>
    /// <returns>The shader's forward local matrix.</returns>
    private static SKMatrix BrushMatrix(Brush brush, Rect bounds)
    {
        var matrix = Matrix.Identity;
        var relative = brush.RelativeTransform?.Value ?? Matrix.Identity;
        if (!relative.IsIdentity && bounds.Width > 0 && bounds.Height > 0)
        {
            matrix.Translate(-bounds.X, -bounds.Y);
            matrix.Scale(1 / bounds.Width, 1 / bounds.Height);
            matrix.Append(relative);
            matrix.Scale(bounds.Width, bounds.Height);
            matrix.Translate(bounds.X, bounds.Y);
        }

        matrix.Append(brush.Transform?.Value ?? Matrix.Identity);
        return new()
        {
            ScaleX = (float)matrix.M11,
            SkewX = (float)matrix.M21,
            TransX = (float)matrix.OffsetX,
            SkewY = (float)matrix.M12,
            ScaleY = (float)matrix.M22,
            TransY = (float)matrix.OffsetY,
            Persp2 = 1,
        };
    }

    /// <summary>Prepares native stops shared by linear and radial gradient shaders.</summary>
    /// <param name="brush">The gradient resource.</param>
    /// <param name="stops">The sorted clipped stop snapshot.</param>
    /// <returns>The encoded colors and normalized positions.</returns>
    private static (SKColor[] Colors, float[] Positions) ShaderStops(GradientBrush brush, StopSnapshot[] stops)
    {
        var positions = new float[stops.Length];
        for (var index = 0; index < stops.Length; index++)
        {
            positions[index] = (float)stops[index].Offset;
        }

        if (brush.ColorInterpolationMode == ColorInterpolationMode.ScRgbLinearInterpolation)
        {
            return LinearLightStops(brush, stops, positions);
        }

        var colors = new SKColor[stops.Length];
        for (var index = 0; index < stops.Length; index++)
        {
            colors[index] = ToSkiaColor(stops[index].Color, brush.Opacity);
        }

        return (colors, positions);
    }

    /// <summary>Samples linear-light color intervals before encoding native shader stops.</summary>
    /// <param name="brush">The source brush.</param>
    /// <param name="stops">The sorted stop snapshot.</param>
    /// <param name="positions">The normalized positions.</param>
    /// <returns>The expanded encoded colors and positions.</returns>
    private static (SKColor[] Colors, float[] Positions) LinearLightStops(GradientBrush brush, IReadOnlyList<StopSnapshot> stops, float[] positions)
    {
        var capacity = ((stops.Count - 1) * LinearInterpolationSubdivisions) + 1;
        var colors = new List<SKColor>(capacity);
        var expandedPositions = new List<float>(capacity);
        AddLinearColor(colors, stops[0].Color, brush.Opacity);
        expandedPositions.Add(positions[0]);
        for (var index = 1; index < stops.Count; index++)
        {
            var previous = stops[index - 1].Color;
            var current = stops[index].Color;
            var previousPosition = positions[index - 1];
            var currentPosition = positions[index];
            if (currentPosition <= previousPosition)
            {
                AddLinearColor(colors, current, brush.Opacity);
                expandedPositions.Add(currentPosition);
                continue;
            }

            for (var subdivision = 1; subdivision <= LinearInterpolationSubdivisions; subdivision++)
            {
                var amount = subdivision / (float)LinearInterpolationSubdivisions;
                colors.Add(InterpolateLinear(previous, current, amount, brush.Opacity));
                expandedPositions.Add(previousPosition + ((currentPosition - previousPosition) * amount));
            }
        }

        return ([.. colors], [.. expandedPositions]);
    }

    /// <summary>Adds one color to an expanded linear-light gradient.</summary>
    /// <param name="colors">The destination colors.</param>
    /// <param name="color">The source color.</param>
    /// <param name="opacity">The brush opacity.</param>
    private static void AddLinearColor(List<SKColor> colors, Color color, double opacity) => colors.Add(new(
        ToSrgbByte(color.ScR),
        ToSrgbByte(color.ScG),
        ToSrgbByte(color.ScB),
        ToChannelByte(color.ScA * opacity)));

    /// <summary>Interpolates two source colors in linear light, then encodes the native stop color.</summary>
    /// <param name="start">The starting color.</param>
    /// <param name="end">The ending color.</param>
    /// <param name="amount">The interval fraction.</param>
    /// <param name="opacity">The brush opacity.</param>
    /// <returns>The encoded native color.</returns>
    private static SKColor InterpolateLinear(Color start, Color end, float amount, double opacity) => new(
        ToSrgbByte(Lerp(start.ScR, end.ScR, amount)),
        ToSrgbByte(Lerp(start.ScG, end.ScG, amount)),
        ToSrgbByte(Lerp(start.ScB, end.ScB, amount)),
        ToChannelByte(Lerp(start.ScA, end.ScA, amount) * opacity));

    /// <summary>Interpolates two channel values.</summary>
    /// <param name="start">The starting value.</param>
    /// <param name="end">The ending value.</param>
    /// <param name="amount">The interval fraction.</param>
    /// <returns>The interpolated value.</returns>
    private static float Lerp(float start, float end, float amount) => start + ((end - start) * amount);

    /// <summary>Snapshots and stably orders mutable stops for one render pass.</summary>
    /// <param name="brush">The source brush.</param>
    /// <returns>The ordered stop values.</returns>
    private static StopSnapshot[] SnapshotStops(GradientBrush brush)
    {
        var gradientStops = brush.GradientStops;
        if (gradientStops is null)
        {
            return [];
        }

        var stops = new StopSnapshot[gradientStops.Count];
        for (var index = 0; index < stops.Length; index++)
        {
            var stop = gradientStops[index];
            stops[index] = new(stop.Color, stop.Offset, index);
        }

        Array.Sort(stops, static (left, right) =>
        {
            var order = NormalizeOffset(left.Offset).CompareTo(NormalizeOffset(right.Offset));
            return order != 0 ? order : left.InsertionIndex.CompareTo(right.InsertionIndex);
        });
        return stops;
    }

    /// <summary>Clips a sorted WPF gradient to the Skia unit interval after evaluating its boundary colors.</summary>
    /// <param name="stops">The sorted source stops.</param>
    /// <param name="interpolationMode">The color space used to evaluate clipped boundaries.</param>
    /// <returns>Stops whose offsets are valid Skia unit positions.</returns>
    private static StopSnapshot[] ClipStops(StopSnapshot[] stops, ColorInterpolationMode interpolationMode)
    {
        if (stops.Length < 2)
        {
            return stops;
        }

        var clipped = new List<StopSnapshot>(stops.Length + BoundaryStopCount);
        var hasStartBoundary = Array.Exists(stops, static stop => NormalizeOffset(stop.Offset).CompareTo(0) == 0);
        var hasEndBoundary = Array.Exists(stops, static stop => NormalizeOffset(stop.Offset).CompareTo(1) == 0);
        if (!hasStartBoundary)
        {
            clipped.Add(new(EvaluateColor(stops, 0, interpolationMode), 0, -1));
        }

        for (var index = 0; index < stops.Length; index++)
        {
            var offset = NormalizeOffset(stops[index].Offset);
            if (offset >= 0 && offset <= 1)
            {
                clipped.Add(stops[index] with { Offset = offset });
            }
        }

        if (!hasEndBoundary)
        {
            clipped.Add(new(EvaluateColor(stops, 1, interpolationMode), 1, int.MaxValue));
        }

        return [.. clipped];
    }

    /// <summary>Evaluates the sorted WPF gradient at one unit-axis position before clipping.</summary>
    /// <param name="stops">The sorted stop snapshot.</param>
    /// <param name="position">The axis position.</param>
    /// <param name="interpolationMode">The interpolation color space.</param>
    /// <returns>The evaluated boundary color.</returns>
    private static Color EvaluateColor(IReadOnlyList<StopSnapshot> stops, double position, ColorInterpolationMode interpolationMode)
    {
        if (position < NormalizeOffset(stops[0].Offset))
        {
            return stops[0].Color;
        }

        var lowerIndex = 0;
        while (lowerIndex < stops.Count - 1 && NormalizeOffset(stops[lowerIndex + 1].Offset) <= position)
        {
            lowerIndex++;
        }

        if (lowerIndex == stops.Count - 1)
        {
            return stops[lowerIndex].Color;
        }

        var lower = stops[lowerIndex];
        var upper = stops[lowerIndex + 1];
        var lowerOffset = NormalizeOffset(lower.Offset);
        var upperOffset = NormalizeOffset(upper.Offset);
        if (upperOffset <= lowerOffset)
        {
            return upper.Color;
        }

        var amount = (float)((position - lowerOffset) / (upperOffset - lowerOffset));
        return interpolationMode == ColorInterpolationMode.ScRgbLinearInterpolation
            ? Color.FromScRgb(
                Lerp(lower.Color.ScA, upper.Color.ScA, amount),
                Lerp(lower.Color.ScR, upper.Color.ScR, amount),
                Lerp(lower.Color.ScG, upper.Color.ScG, amount),
                Lerp(lower.Color.ScB, upper.Color.ScB, amount))
            : Color.FromArgb(
                InterpolateByte(lower.Color.A, upper.Color.A, amount),
                InterpolateByte(lower.Color.R, upper.Color.R, amount),
                InterpolateByte(lower.Color.G, upper.Color.G, amount),
                InterpolateByte(lower.Color.B, upper.Color.B, amount));
    }

    /// <summary>Maps a WPF brush point to device-independent content coordinates.</summary>
    /// <param name="point">The brush point.</param>
    /// <param name="mappingMode">The mapping mode.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The Skia point.</returns>
    private static SKPoint MapPoint(Point point, BrushMappingMode mappingMode, Rect bounds) => mappingMode == BrushMappingMode.RelativeToBoundingBox
        ? new((float)(bounds.X + (point.X * bounds.Width)), (float)(bounds.Y + (point.Y * bounds.Height)))
        : new((float)point.X, (float)point.Y);

    /// <summary>Maps non-finite offsets to deterministic WPF-compatible axis boundaries.</summary>
    /// <param name="offset">The requested stop offset.</param>
    /// <returns>The sortable finite value.</returns>
    private static double NormalizeOffset(double offset)
    {
        if (double.IsNaN(offset) || double.IsNegativeInfinity(offset))
        {
            return 0;
        }

        return double.IsPositiveInfinity(offset) ? 1 : offset;
    }

    /// <summary>Maps WPF spread modes to Skia tile modes.</summary>
    /// <param name="spreadMethod">The spread method.</param>
    /// <returns>The tile mode.</returns>
    private static SKShaderTileMode TileMode(GradientSpreadMethod spreadMethod) => spreadMethod switch
    {
        GradientSpreadMethod.Pad => SKShaderTileMode.Clamp,
        GradientSpreadMethod.Reflect => SKShaderTileMode.Mirror,
        GradientSpreadMethod.Repeat => SKShaderTileMode.Repeat,
        _ => throw new ArgumentOutOfRangeException(nameof(spreadMethod)),
    };

    /// <summary>Converts a WPF color and brush opacity into native encoded color.</summary>
    /// <param name="color">The source color.</param>
    /// <param name="opacity">The brush opacity.</param>
    /// <returns>The native color.</returns>
    private static SKColor ToSkiaColor(Color color, double opacity) => new(
        color.R,
        color.G,
        color.B,
        (byte)Math.Round(color.A * opacity));

    /// <summary>Encodes a linear-light component into an eight-bit sRGB channel.</summary>
    /// <param name="linear">The linear-light component.</param>
    /// <returns>The encoded channel.</returns>
    private static byte ToSrgbByte(float linear)
    {
        linear = Math.Clamp(linear, 0, 1);
        var encoded = linear <= LinearSrgbThreshold
            ? linear * SrgbLinearDivisor
            : (SrgbTransferScale * Math.Pow(linear, 1.0 / SrgbTransferExponent)) - SrgbTransferOffset;
        return (byte)Math.Round(encoded * byte.MaxValue);
    }

    /// <summary>Clamps and rounds a normalized channel to its eight-bit representation.</summary>
    /// <param name="value">The normalized channel.</param>
    /// <returns>The encoded channel.</returns>
    private static byte ToChannelByte(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * byte.MaxValue);

    /// <summary>Interpolates an encoded eight-bit color channel without re-normalizing the byte-space result.</summary>
    /// <param name="start">The starting channel.</param>
    /// <param name="end">The ending channel.</param>
    /// <param name="amount">The interval fraction.</param>
    /// <returns>The rounded encoded channel.</returns>
    private static byte InterpolateByte(byte start, byte end, float amount) => (byte)Math.Round(Lerp(start, end, amount));

    /// <summary>Stores one stop value and its stable source position.</summary>
    /// <param name="Color">The stop color.</param>
    /// <param name="Offset">The stop offset.</param>
    /// <param name="InsertionIndex">The source index.</param>
    private readonly record struct StopSnapshot(Color Color, double Offset, int InsertionIndex);
}
