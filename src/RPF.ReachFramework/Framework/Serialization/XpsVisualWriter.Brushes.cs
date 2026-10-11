// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Xps.Serialization;

/// <content>Writes paths with their brushes and pens. Brush coordinates are written in page units, which fixed page markup requires.</content>
internal sealed partial class XpsVisualWriter
{
    /// <summary>The half that centers a tile or widens bounds by half a stroke.</summary>
    private const double Half = 0.5;

    /// <summary>The number of times an odd list of dashes is written, which makes it even.</summary>
    private const int OddDashRepeats = 2;

    /// <summary>The miter limit a path has when it names none.</summary>
    private const double DefaultMiterLimit = 10;

    /// <summary>Converts a brush to one that can be written.</summary>
    /// <param name="brush">The brush, or null.</param>
    /// <returns>The brush; a solid brush for a gradient with one stop; null for no brush, a fully transparent brush and a kind that cannot be written.</returns>
    private static Brush? Writable(Brush? brush)
    {
        if (brush is null or { Opacity: <= 0 } or SolidColorBrush { Color.A: 0 })
        {
            return null;
        }

        if (brush is GradientBrush gradient)
        {
            return gradient.GradientStops switch
            {
                null or { Count: 0 } => null,
                { Count: 1 } stops => new SolidColorBrush(stops[0].Color) { Opacity = gradient.Opacity },
                _ => gradient,
            };
        }

        if (brush is ImageBrush { ImageSource: DrawingImage { Drawing: { } drawing } } image)
        {
            return ToDrawingBrush(image, drawing);
        }

        return IsWritableKind(brush) ? brush : null;
    }

    /// <summary>Determines whether a brush is a solid color, or paints with a bitmap, a drawing or a visual that exists.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>Whether the brush can be written as it is.</returns>
    private static bool IsWritableKind(Brush brush) =>
        brush is SolidColorBrush or ImageBrush { ImageSource: BitmapSource { Width: > 0, Height: > 0 } } or DrawingBrush { Drawing: not null } or VisualBrush { Visual: not null };

    /// <summary>Determines whether a number is zero.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number is zero.</returns>
    private static bool IsZero(double value) => Math.Abs(value) <= double.Epsilon;

    /// <summary>Replaces an image brush over a drawing image with a drawing brush of the same layout.</summary>
    /// <param name="brush">The image brush.</param>
    /// <param name="drawing">The drawing of the image.</param>
    /// <returns>The drawing brush.</returns>
    private static DrawingBrush ToDrawingBrush(ImageBrush brush, Media.Drawing drawing) => new(drawing)
    {
        Opacity = brush.Opacity,
        Transform = brush.Transform,
        RelativeTransform = brush.RelativeTransform,
        Viewbox = brush.Viewbox,
        ViewboxUnits = brush.ViewboxUnits,
        Viewport = brush.Viewport,
        ViewportUnits = brush.ViewportUnits,
        TileMode = brush.TileMode,
        Stretch = brush.Stretch,
        AlignmentX = brush.AlignmentX,
        AlignmentY = brush.AlignmentY,
    };

    /// <summary>Gets the transform that maps the unit square to a rectangle.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>The transform.</returns>
    private static Matrix UnitToBounds(Rect bounds) => new(bounds.Width, 0, 0, bounds.Height, bounds.X, bounds.Y);

    /// <summary>Gets the transform from the space of the content of a tile brush to the space the brush fills.</summary>
    /// <param name="viewbox">The part of the content that is shown.</param>
    /// <param name="viewport">The rectangle it is stretched to.</param>
    /// <param name="brushTransform">The transform of the brush in page units, or null.</param>
    /// <returns>The transform.</returns>
    private static Matrix ContentToParent(Rect viewbox, Rect viewport, Matrix? brushTransform)
    {
        var scaleX = viewport.Width / viewbox.Width;
        var scaleY = viewport.Height / viewbox.Height;
        var result = new Matrix(scaleX, 0, 0, scaleY, viewport.X - (viewbox.X * scaleX), viewport.Y - (viewbox.Y * scaleY));
        return brushTransform is { } transform ? result * transform : result;
    }

    /// <summary>Combines the relative transform and the transform of a brush into one transform in page units.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="bounds">The bounds the brush fills, which its relative transform refers to.</param>
    /// <returns>The transform, or null when the brush has none.</returns>
    private static Matrix? AbsoluteTransform(Brush brush, Rect bounds)
    {
        var result = Matrix.Identity;
        var toBounds = UnitToBounds(bounds);
        if (brush.RelativeTransform is { Value: { IsIdentity: false } relative } && toBounds.HasInverse)
        {
            var toUnit = toBounds;
            toUnit.Invert();
            result = toUnit * relative * toBounds;
        }

        if (brush.Transform is { Value: { IsIdentity: false } transform })
        {
            result *= transform;
        }

        return result.IsIdentity ? null : result;
    }

    /// <summary>Places a size inside a rectangle.</summary>
    /// <param name="outer">The rectangle.</param>
    /// <param name="size">The size to place.</param>
    /// <param name="brush">The brush whose alignment decides the position.</param>
    /// <returns>The placed rectangle.</returns>
    private static Rect Align(Rect outer, Size size, TileBrush brush)
    {
        var horizontal = brush.AlignmentX switch { AlignmentX.Left => 0, AlignmentX.Right => 1, _ => Half };
        var vertical = brush.AlignmentY switch { AlignmentY.Top => 0, AlignmentY.Bottom => 1, _ => Half };
        return new(outer.X + ((outer.Width - size.Width) * horizontal), outer.Y + ((outer.Height - size.Height) * vertical), size.Width, size.Height);
    }

    /// <summary>Works out the source and destination rectangles of a tile brush in absolute units. Markup always stretches the source over the destination.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="content">The bounds of the brush content.</param>
    /// <param name="bounds">The bounds the brush fills.</param>
    /// <returns>The rectangles, or null when either has no area.</returns>
    private static (Rect Viewbox, Rect Viewport)? TileOf(TileBrush brush, Rect content, Rect bounds)
    {
        var box = brush.Viewbox;
        var port = brush.Viewport;
        var viewbox = brush.ViewboxUnits == BrushMappingMode.Absolute
            ? box
            : new(content.X + (box.X * content.Width), content.Y + (box.Y * content.Height), box.Width * content.Width, box.Height * content.Height);
        var viewport = brush.ViewportUnits == BrushMappingMode.Absolute
            ? port
            : new(bounds.X + (port.X * bounds.Width), bounds.Y + (port.Y * bounds.Height), port.Width * bounds.Width, port.Height * bounds.Height);
        if (!HasArea(viewbox) || !HasArea(viewport))
        {
            return null;
        }

        var scaleX = viewport.Width / viewbox.Width;
        var scaleY = viewport.Height / viewbox.Height;
        return brush.Stretch switch
        {
            Stretch.None => (viewbox, Align(viewport, viewbox.Size, brush)),
            Stretch.Uniform => (viewbox, Align(viewport, Scale(viewbox.Size, Math.Min(scaleX, scaleY)), brush)),
            Stretch.UniformToFill => (Align(viewbox, Scale(viewport.Size, 1 / Math.Max(scaleX, scaleY)), brush), viewport),
            _ => (viewbox, viewport),
        };
    }

    /// <summary>Scales a size.</summary>
    /// <param name="size">The size.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The scaled size.</returns>
    private static Size Scale(Size size, double factor) => new(size.Width * factor, size.Height * factor);

    /// <summary>Determines whether a rectangle has a finite position and a positive area.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>Whether the rectangle can be a tile source or destination.</returns>
    private static bool HasArea(Rect rect) => XpsMarkupText.IsRenderable(rect) && rect.Width > 0 && rect.Height > 0;

    /// <summary>Formats the dashes of a pen, which markup needs as an even number of lengths.</summary>
    /// <param name="dashes">The dash and gap lengths.</param>
    /// <returns>The text.</returns>
    private static string DashText(DoubleCollection dashes)
    {
        var text = new StringBuilder();
        var repeats = int.IsEvenInteger(dashes.Count) ? 1 : OddDashRepeats;
        for (var repeat = 0; repeat < repeats; repeat++)
        {
            foreach (var dash in dashes)
            {
                _ = text.Append(text.Length == 0 ? string.Empty : " ").Append(XpsMarkupText.Number(Math.Abs(dash)));
            }
        }

        return text.ToString();
    }

    /// <summary>Gets the attribute text of a brush that needs no element: an opaque solid color.</summary>
    /// <param name="brush">The brush, or null.</param>
    /// <returns>The color text, or null for any other brush.</returns>
    private string? ColorText(Brush? brush) => brush is SolidColorBrush { Opacity: >= 1 } solid ? ColorText(solid.Color) : null;

    /// <summary>Formats a color. A color with a color profile is written as a context color, and its profile becomes a part of the page.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The text.</returns>
    private string ColorText(Color color) => color.ColorContext is { } colorContext
        ? XpsColorContextWriter.ContextColorText(color, XpsColorContextWriter.EscapedText(colorContexts.GetUri(colorContext)), CultureInfo.InvariantCulture)
        : XpsMarkupText.Color(color);

    /// <summary>Writes a geometry as a path.</summary>
    /// <param name="geometry">The geometry, or null.</param>
    /// <param name="fillBrush">The brush that fills the geometry, or null.</param>
    /// <param name="pen">The pen that outlines the geometry, or null.</param>
    private void WritePath(Geometry? geometry, Brush? fillBrush, Pen? pen)
    {
        var data = XpsGeometryMarkup.Create(geometry);
        var fill = Writable(fillBrush);
        var strokePen = pen is { Thickness: > 0 } ? pen : null;
        var stroke = Writable(strokePen?.Brush);
        if (data.IsEmpty || geometry is null || (fill is null && stroke is null))
        {
            return;
        }

        WritePath(data, geometry.Bounds, fill, stroke is null ? null : strokePen);
    }

    /// <summary>Writes a path element.</summary>
    /// <param name="data">The geometry of the path.</param>
    /// <param name="bounds">The bounds of the geometry.</param>
    /// <param name="fill">The fill, or null.</param>
    /// <param name="pen">The pen of the stroke, or null for a path without a stroke.</param>
    private void WritePath(in XpsGeometryMarkup data, Rect bounds, Brush? fill, Pen? pen)
    {
        var stroke = Writable(pen?.Brush);
        writer.WriteStartElement(XpsMarkup.Path);
        WriteOptionalAttribute(XpsMarkup.Fill, ColorText(fill));
        WriteOptionalAttribute(XpsMarkup.Stroke, ColorText(stroke));
        WritePenAttributes(pen);
        WriteOptionalAttribute(XpsMarkup.Data, data.Abbreviated);
        WritePathBrushes(bounds, fill, stroke, pen?.Thickness ?? 0);
        if (data.Abbreviated is null)
        {
            data.WriteElement(writer, $"{XpsMarkup.Path}.{XpsMarkup.Data}");
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the fill and the stroke of a path that need an element.</summary>
    /// <param name="bounds">The bounds of the geometry.</param>
    /// <param name="fill">The fill, or null.</param>
    /// <param name="stroke">The stroke, or null.</param>
    /// <param name="thickness">The thickness of the stroke.</param>
    private void WritePathBrushes(Rect bounds, Brush? fill, Brush? stroke, double thickness)
    {
        if (fill is not null && ColorText(fill) is null)
        {
            WriteBrushElement($"{XpsMarkup.Path}.{XpsMarkup.Fill}", fill, bounds);
        }

        if (stroke is null || ColorText(stroke) is not null)
        {
            return;
        }

        bounds.Inflate(thickness * Half, thickness * Half);
        WriteBrushElement($"{XpsMarkup.Path}.{XpsMarkup.Stroke}", stroke, bounds);
    }

    /// <summary>Writes an attribute when it has a value.</summary>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The value, or null to write nothing.</param>
    private void WriteOptionalAttribute(string name, string? value)
    {
        if (value is null)
        {
            return;
        }

        writer.WriteAttributeString(name, value);
    }

    /// <summary>Writes the stroke attributes of a pen that differ from the defaults of a path.</summary>
    /// <param name="pen">The pen, or null for a path without a stroke.</param>
    private void WritePenAttributes(Pen? pen)
    {
        if (pen is null)
        {
            return;
        }

        writer.WriteAttributeString("StrokeThickness", XpsMarkupText.Number(pen.Thickness));
        if (pen.DashStyle is { Dashes: { Count: > 0 } dashes } style)
        {
            writer.WriteAttributeString("StrokeDashArray", DashText(dashes));
            WriteOptionalAttribute("StrokeDashOffset", IsZero(style.Offset) ? null : XpsMarkupText.Number(style.Offset));
            WriteOptionalAttribute("StrokeDashCap", pen.DashCap == PenLineCap.Flat ? null : pen.DashCap.ToString());
        }

        WriteOptionalAttribute("StrokeStartLineCap", pen.StartLineCap == PenLineCap.Flat ? null : pen.StartLineCap.ToString());
        WriteOptionalAttribute("StrokeEndLineCap", pen.EndLineCap == PenLineCap.Flat ? null : pen.EndLineCap.ToString());
        if (pen.LineJoin != PenLineJoin.Miter)
        {
            writer.WriteAttributeString("StrokeLineJoin", pen.LineJoin.ToString());
            return;
        }

        WriteOptionalAttribute("StrokeMiterLimit", IsZero(pen.MiterLimit - DefaultMiterLimit) ? null : XpsMarkupText.Number(Math.Max(pen.MiterLimit, 1)));
    }

    /// <summary>Writes a brush inside a property element.</summary>
    /// <param name="propertyElement">The name of the property element, such as <c>Path.Fill</c>.</param>
    /// <param name="brush">The brush, which <see cref="Writable"/> has accepted.</param>
    /// <param name="bounds">The bounds the brush fills, which relative brush coordinates refer to.</param>
    private void WriteBrushElement(string propertyElement, Brush brush, Rect bounds)
    {
        if (Writable(brush) is not { } writable)
        {
            return;
        }

        writer.WriteStartElement(propertyElement);
        if (writable is SolidColorBrush solid)
        {
            writer.WriteStartElement(nameof(SolidColorBrush));
            writer.WriteAttributeString(nameof(SolidColorBrush.Color), ColorText(solid.Color));
            WriteBrushState(solid, null);
            writer.WriteEndElement();
        }
        else if (writable is GradientBrush gradient)
        {
            WriteGradient(gradient, bounds);
        }
        else if (writable is TileBrush tile)
        {
            WriteTile(tile, bounds);
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the opacity and the transform of a brush.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="transform">The transform in page units, or null for none.</param>
    private void WriteBrushState(Brush brush, Matrix? transform)
    {
        WriteOptionalAttribute(XpsMarkup.Opacity, brush.Opacity >= 1 ? null : XpsMarkupText.Number(brush.Opacity));
        WriteOptionalAttribute(XpsMarkup.Transform, transform is { } matrix ? XpsMarkupText.Matrix(matrix) : null);
    }

    /// <summary>Writes a linear or radial gradient brush with its stops.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="bounds">The bounds the brush fills.</param>
    private void WriteGradient(GradientBrush brush, Rect bounds)
    {
        var name = brush is LinearGradientBrush ? nameof(LinearGradientBrush) : nameof(RadialGradientBrush);
        var scale = brush.MappingMode == BrushMappingMode.Absolute ? Matrix.Identity : UnitToBounds(bounds);
        writer.WriteStartElement(name);
        writer.WriteAttributeString(nameof(GradientBrush.MappingMode), XpsMarkup.Absolute);
        if (brush is LinearGradientBrush linear)
        {
            writer.WriteAttributeString(nameof(LinearGradientBrush.StartPoint), XpsMarkupText.Point(scale.Transform(linear.StartPoint)));
            writer.WriteAttributeString(nameof(LinearGradientBrush.EndPoint), XpsMarkupText.Point(scale.Transform(linear.EndPoint)));
        }
        else if (brush is RadialGradientBrush radial)
        {
            writer.WriteAttributeString(nameof(RadialGradientBrush.Center), XpsMarkupText.Point(scale.Transform(radial.Center)));
            writer.WriteAttributeString(nameof(RadialGradientBrush.GradientOrigin), XpsMarkupText.Point(scale.Transform(radial.GradientOrigin)));
            writer.WriteAttributeString(nameof(RadialGradientBrush.RadiusX), XpsMarkupText.Number(Math.Abs(radial.RadiusX * scale.M11)));
            writer.WriteAttributeString(nameof(RadialGradientBrush.RadiusY), XpsMarkupText.Number(Math.Abs(radial.RadiusY * scale.M22)));
        }

        WriteOptionalAttribute(nameof(GradientBrush.SpreadMethod), brush.SpreadMethod == GradientSpreadMethod.Pad ? null : brush.SpreadMethod.ToString());
        WriteOptionalAttribute(
            nameof(GradientBrush.ColorInterpolationMode),
            brush.ColorInterpolationMode == ColorInterpolationMode.SRgbLinearInterpolation ? null : brush.ColorInterpolationMode.ToString());
        WriteBrushState(brush, AbsoluteTransform(brush, bounds));
        writer.WriteStartElement($"{name}.{nameof(GradientBrush.GradientStops)}");
        foreach (var stop in brush.GradientStops)
        {
            writer.WriteStartElement(nameof(GradientStop));
            writer.WriteAttributeString(nameof(GradientStop.Color), ColorText(stop.Color));
            writer.WriteAttributeString(nameof(GradientStop.Offset), XpsMarkupText.Number(stop.Offset));
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    /// <summary>Writes an image brush, or a visual brush for a drawing or a visual.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="bounds">The bounds the brush fills.</param>
    private void WriteTile(TileBrush brush, Rect bounds)
    {
        var bitmap = (brush as ImageBrush)?.ImageSource as BitmapSource;
        var content = brush switch
        {
            DrawingBrush { Drawing: { } drawing } => drawing.Bounds,
            VisualBrush { Visual: { } visual } => VisualTreeHelper.GetDescendantBounds(visual),
            _ => bitmap is null ? Rect.Empty : new(0, 0, bitmap.Width, bitmap.Height),
        };
        if (!HasArea(content) || TileOf(brush, content, bounds) is not { } tile)
        {
            return;
        }

        writer.WriteStartElement(bitmap is null ? nameof(VisualBrush) : nameof(ImageBrush));
        if (bitmap is not null)
        {
            writer.WriteAttributeString(nameof(ImageBrush.ImageSource), images.GetUri(bitmap).OriginalString);
        }

        writer.WriteAttributeString(nameof(TileBrush.Viewbox), XpsMarkupText.Rect(tile.Viewbox));
        writer.WriteAttributeString(nameof(TileBrush.Viewport), XpsMarkupText.Rect(tile.Viewport));
        writer.WriteAttributeString(nameof(TileBrush.ViewboxUnits), XpsMarkup.Absolute);
        writer.WriteAttributeString(nameof(TileBrush.ViewportUnits), XpsMarkup.Absolute);
        writer.WriteAttributeString(nameof(TileBrush.TileMode), brush.TileMode.ToString());
        var transform = AbsoluteTransform(brush, bounds);
        WriteBrushState(brush, transform);
        if (bitmap is null)
        {
            WriteBrushContent(brush, ContentToParent(tile.Viewbox, tile.Viewport, transform));
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the drawing or the visual a brush paints with, inside the canvas a visual brush needs.</summary>
    /// <param name="brush">The drawing brush or visual brush.</param>
    /// <param name="toParent">The transform from the space of the content to the space the brush fills.</param>
    private void WriteBrushContent(TileBrush brush, Matrix toParent)
    {
        writer.WriteStartElement($"{nameof(VisualBrush)}.{nameof(VisualBrush.Visual)}");
        writer.WriteStartElement(XpsMarkup.Canvas);

        // The content of a brush has a space of its own, which the viewbox maps to the tile and the brush transform to the shape; the resolution follows that mapping.
        var outer = _toPage;
        _toPage = toParent * outer;
        var repeats = brush.TileMode != TileMode.None;
        _repeatingBrushes += repeats ? 1 : 0;
        if (brush is DrawingBrush drawing)
        {
            WriteDrawing(drawing.Drawing);
        }
        else if (brush is VisualBrush { Visual: { } visual })
        {
            // The brush paints the content of the visual in the coordinate space of the visual itself.
            WritePageContent(visual, true);
        }

        _repeatingBrushes -= repeats ? 1 : 0;
        _toPage = outer;
        writer.WriteEndElement();
        writer.WriteEndElement();
    }
}
