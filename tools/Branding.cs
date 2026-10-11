// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#:package SkiaSharp

using SkiaSharp;

namespace ReactivePresentationFoundation.Tools;

/// <summary>Exports the Reactive Presentation Foundation brand assets.</summary>
internal static class Branding
{
    /// <summary>Standard icon output width.</summary>
    private const int IconSize = 128;

    /// <summary>Small icon output width.</summary>
    private const int SmallIconSize = 32;

    /// <summary>Square logo output width.</summary>
    private const int LogoSize = 512;

    /// <summary>Wide header output width.</summary>
    private const int HeaderWidth = 1200;

    /// <summary>Wide header output height.</summary>
    private const int HeaderHeight = 280;

    /// <summary>Square SVG view box size.</summary>
    private const int CanvasSize = 256;

    /// <summary>Header mark horizontal offset.</summary>
    private const int HeaderOffsetX = 32;

    /// <summary>Header mark vertical offset.</summary>
    private const int HeaderOffsetY = 12;

    /// <summary>Foundation left coordinate.</summary>
    private const int FoundationLeft = 60;

    /// <summary>Foundation top coordinate.</summary>
    private const int FoundationTop = 48;

    /// <summary>Foundation right coordinate.</summary>
    private const int FoundationRight = 204;

    /// <summary>Foundation bottom coordinate.</summary>
    private const int FoundationBottom = 208;

    /// <summary>Foundation corner radius.</summary>
    private const int FoundationRadius = 24;

    /// <summary>Foundation border width.</summary>
    private const int FoundationStrokeWidth = 4;

    /// <summary>Waveform stroke width.</summary>
    private const int WaveStrokeWidth = 16;

    /// <summary>Alpha used for monochrome foundation fill.</summary>
    private const int MonoFillAlpha = 31;

    /// <summary>Primary header label font size.</summary>
    private const int PrimaryLabelSize = 22;

    /// <summary>Product header label font size.</summary>
    private const int ProductLabelSize = 42;

    /// <summary>Tagline header label font size.</summary>
    private const int TaglineLabelSize = 25;

    /// <summary>Primary and product label horizontal position.</summary>
    private const int PrimaryLabelX = 308;

    /// <summary>Primary label baseline.</summary>
    private const int PrimaryLabelY = 98;

    /// <summary>Product label baseline.</summary>
    private const int ProductLabelY = 150;

    /// <summary>Tagline label horizontal position.</summary>
    private const int TaglineLabelX = 310;

    /// <summary>Tagline label baseline.</summary>
    private const int TaglineLabelY = 198;

    /// <summary>Wave gradient origin x-coordinate.</summary>
    private const int GradientStartX = 35;

    /// <summary>Wave gradient origin y-coordinate.</summary>
    private const int GradientStartY = 76;

    /// <summary>Wave gradient end x-coordinate.</summary>
    private const int GradientEndX = 222;

    /// <summary>Wave gradient end y-coordinate.</summary>
    private const int GradientEndY = 180;

    /// <summary>PNG encoder quality.</summary>
    private const int PngQuality = 100;

    /// <summary>Square view box scale base.</summary>
    private const float CanvasScaleBase = 256F;

    /// <summary>Middle stop position for the waveform gradient.</summary>
    private const float GradientMiddle = 0.55F;

    /// <summary>Opaque white palette color.</summary>
    private const string White = "#FFFFFF";

    /// <summary>Opaque black palette color.</summary>
    private const string Black = "#000000";

    /// <summary>SVG gradient paint reference.</summary>
    private const string WavePaint = "url(#wave)";

    /// <summary>Light palette foreground color.</summary>
    private const string LightForeground = "#132044";

    /// <summary>Light palette foundation fill.</summary>
    private const string LightFoundation = "#EAF0FF";

    /// <summary>Light palette foundation border.</summary>
    private const string LightBorder = "#B7C8F4";

    /// <summary>Dark palette foundation fill.</summary>
    private const string DarkFoundation = "#202A50";

    /// <summary>Dark palette foundation border.</summary>
    private const string DarkBorder = "#5367A8";

    /// <summary>Dark palette header backdrop.</summary>
    private const string DarkBackdrop = "#0C1226";

    /// <summary>Waveform gradient start color.</summary>
    private const string GradientStart = "#3A7BFF";

    /// <summary>Waveform gradient middle color.</summary>
    private const string GradientMiddleColor = "#7A3DFF";

    /// <summary>Waveform gradient end color.</summary>
    private const string GradientEnd = "#C06CFF";

    /// <summary>SVG path defining the continuous waveform mark.</summary>
    private const string Wave = "M 35 139 C 48 139 49 112 61 112 C 73 112 72 166 85 166 C 97 166 100 146 100 126 L 100 76 L 143 76 C 180 76 180 125 143 125 L 100 125 C 126 125 141 140 " +
        "156 161 C 171 182 180 182 193 151 C 204 125 211 139 222 139";

    /// <summary>Full product name rendered in the branding assets.</summary>
    private const string Product = "Reactive Presentation Foundation";

    /// <summary>Product tagline rendered in the header assets.</summary>
    private const string Tagline = "Build once. Run everywhere. Reactively.";

    /// <summary>Exports every supported branding variant to the repository assets folder.</summary>
    /// <param name="args">Optional icon-only regeneration selection.</param>
    private static void Main(string[] args)
    {
        var root = Path.GetFullPath(Environment.CurrentDirectory);
        if (!File.Exists(Path.Combine(root, "RPF.slnx")))
        {
            throw new InvalidOperationException("Run from the RPF repository root.");
        }

        var output = Path.Combine(root, "assets", "branding");
        if (Array.IndexOf(args, "--icon-only") >= 0)
        {
            ExportApplicationIcon(root, output);
            return;
        }

        _ = Directory.CreateDirectory(output);
        Export(output, "rpf-icon", IconSize, false, false, false);
        Export(output, "rpf-icon-32", SmallIconSize, false, false, false);
        Export(output, "rpf-logo-light", LogoSize, false, false, false);
        Export(output, "rpf-logo-dark", LogoSize, true, false, false);
        Export(output, "rpf-mono-black", LogoSize, false, true, false);
        Export(output, "rpf-mono-white", LogoSize, true, true, false);
        Export(output, "rpf-header-light", HeaderWidth, false, false, true);
        Export(output, "rpf-header-dark", HeaderWidth, true, false, true);
        ExportApplicationIcon(root, output);
    }

    /// <summary>Packages the existing PNG frames into the SDK application icon.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="output">The branding asset directory.</param>
    private static void ExportApplicationIcon(string root, string output)
    {
        const ushort IconType = 1;
        const ushort FrameCount = 2;
        const ushort Planes = 1;
        const ushort BitsPerPixel = 32;
        const uint HeaderSize = 6;
        const uint EntrySize = 16;
        var frames = new[] { File.ReadAllBytes(Path.Combine(output, "rpf-icon-32.png")), File.ReadAllBytes(Path.Combine(output, "rpf-icon.png")) };
        var dimensions = new[] { SmallIconSize, IconSize };
        using var stream = File.Create(Path.Combine(root, "src", "RPF.Sdk", "Sdk", "rpf-icon.ico"));
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0);
        writer.Write(IconType);
        writer.Write(FrameCount);
        var offset = HeaderSize + (EntrySize * FrameCount);
        for (var index = 0; index < frames.Length; index++)
        {
            writer.Write(checked((byte)dimensions[index]));
            writer.Write(checked((byte)dimensions[index]));
            writer.Write((ushort)0);
            writer.Write(Planes);
            writer.Write(BitsPerPixel);
            writer.Write(checked((uint)frames[index].Length));
            writer.Write(offset);
            offset += checked((uint)frames[index].Length);
        }

        foreach (var frame in frames)
        {
            writer.Write(frame);
        }
    }

    /// <summary>Writes one SVG and PNG branding variant.</summary>
    /// <param name="output">Directory receiving the exported files.</param>
    /// <param name="name">Base filename for the export.</param>
    /// <param name="width">Output image width.</param>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="header">Whether to include the wide header layout.</param>
    private static void Export(string output, string name, int width, bool dark, bool mono, bool header)
    {
        var height = header ? HeaderHeight : width;
        File.WriteAllText(Path.Combine(output, $"{name}.svg"), BuildSvg(width, height, dark, mono, header));
        ExportPng(output, name, width, height, dark, mono, header);
    }

    /// <summary>Builds the SVG representation of a branding variant.</summary>
    /// <param name="width">Output width.</param>
    /// <param name="height">Output height.</param>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="header">Whether to include the wide header layout.</param>
    /// <returns>The SVG document text.</returns>
    private static string BuildSvg(int width, int height, bool dark, bool mono, bool header)
    {
        var foreground = dark ? White : LightForeground;
        var ink = GetInk(dark, mono);
        var foundation = GetFoundation(dark, mono, ink);
        var border = GetBorder(dark, mono, ink);
        var backdrop = BuildBackdrop(dark, header);
        var symbol = BuildSvgSymbol(foundation, border, ink, mono, header);
        var typography = BuildTypography(foreground, header);
        var viewBox = header ? $"0 0 {HeaderWidth} {HeaderHeight}" : $"0 0 {CanvasSize} {CanvasSize}";

        return string.Concat(
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"{viewBox}\" role=\"img\" aria-label=\"{Product}\"><title>{Product}</title>",
            "<desc>A continuous reactive waveform forms an R over a rounded foundation block.</desc><defs>",
            $"<linearGradient id=\"wave\" x1=\"0\" y1=\"0\" x2=\"1\" y2=\"0.6\"><stop stop-color=\"{GradientStart}\"/>",
            $"<stop offset=\"{GradientMiddle}\" stop-color=\"{GradientMiddleColor}\"/><stop offset=\"1\" stop-color=\"{GradientEnd}\"/></linearGradient></defs>{backdrop}{symbol}{typography}</svg>\n");
    }

    /// <summary>Returns the wave stroke color for the selected palette.</summary>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <returns>The wave stroke color.</returns>
    private static string GetInk(bool dark, bool mono)
    {
        if (!mono)
        {
            return WavePaint;
        }

        return dark ? White : Black;
    }

    /// <summary>Returns the foundation fill color for the selected palette.</summary>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="ink">The monochrome ink color.</param>
    /// <returns>The foundation fill color.</returns>
    private static string GetFoundation(bool dark, bool mono, string ink)
    {
        if (mono)
        {
            return ink;
        }

        return dark ? DarkFoundation : LightFoundation;
    }

    /// <summary>Returns the foundation border color for the selected palette.</summary>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="ink">The monochrome ink color.</param>
    /// <returns>The foundation border color.</returns>
    private static string GetBorder(bool dark, bool mono, string ink)
    {
        if (mono)
        {
            return ink;
        }

        return dark ? DarkBorder : LightBorder;
    }

    /// <summary>Builds the optional SVG backdrop.</summary>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="header">Whether to include the wide header layout.</param>
    /// <returns>The optional backdrop markup.</returns>
    private static string BuildBackdrop(bool dark, bool header)
    {
        if (!header)
        {
            return string.Empty;
        }

        var color = dark ? DarkBackdrop : White;
        return $"<rect width=\"{HeaderWidth}\" height=\"{HeaderHeight}\" rx=\"{FoundationRadius}\" fill=\"{color}\"/>";
    }

    /// <summary>Builds the SVG waveform and foundation group.</summary>
    /// <param name="foundation">Foundation fill color.</param>
    /// <param name="border">Foundation border color.</param>
    /// <param name="ink">Wave stroke color.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="header">Whether the mark belongs to a header layout.</param>
    /// <returns>The SVG symbol markup.</returns>
    private static string BuildSvgSymbol(string foundation, string border, string ink, bool mono, bool header)
    {
        var placement = header ? $"translate({HeaderOffsetX} {HeaderOffsetY})" : string.Empty;
        var fillOpacity = mono ? "0.12" : "1";
        return string.Concat(
            $"<g transform=\"{placement}\"><rect x=\"{FoundationLeft}\" y=\"{FoundationTop}\" width=\"{FoundationRight - FoundationLeft}\" ",
            $"height=\"{FoundationBottom - FoundationTop}\" rx=\"{FoundationRadius}\" fill=\"{foundation}\" fill-opacity=\"{fillOpacity}\" ",
            $"stroke=\"{border}\" stroke-width=\"{FoundationStrokeWidth}\"/><path d=\"{Wave}\" fill=\"none\" stroke=\"{ink}\" ",
            $"stroke-width=\"{WaveStrokeWidth}\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></g>");
    }

    /// <summary>Builds the optional SVG text group.</summary>
    /// <param name="foreground">Text foreground color.</param>
    /// <param name="header">Whether to include the wide header layout.</param>
    /// <returns>The optional typography markup.</returns>
    private static string BuildTypography(string foreground, bool header)
    {
        return header
            ? string.Concat(
            $"<g fill=\"{foreground}\" font-family=\"Segoe UI,Arial,sans-serif\"><text x=\"{PrimaryLabelX}\" y=\"{PrimaryLabelY}\" ",
            $"font-size=\"{PrimaryLabelSize}\" font-weight=\"600\">RPF</text><text x=\"{PrimaryLabelX}\" y=\"{ProductLabelY}\" ",
            $"font-size=\"{ProductLabelSize}\" font-weight=\"600\">{Product}</text><text x=\"{TaglineLabelX}\" y=\"{TaglineLabelY}\" ",
            $"font-size=\"{TaglineLabelSize}\">{Tagline}</text></g>")
            : string.Empty;
    }

    /// <summary>Renders a PNG branding variant with SkiaSharp.</summary>
    /// <param name="output">Directory receiving the PNG file.</param>
    /// <param name="name">Base filename for the export.</param>
    /// <param name="width">Output image width.</param>
    /// <param name="height">Output image height.</param>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="header">Whether to include the wide header layout.</param>
    private static void ExportPng(string output, string name, int width, int height, bool dark, bool mono, bool header)
    {
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        PrepareCanvas(canvas, width, dark, header);
        DrawSymbol(canvas, dark, mono, header);
        if (header)
        {
            DrawTypography(canvas, dark);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        using var stream = File.Open(Path.Combine(output, $"{name}.png"), FileMode.Create, FileAccess.Write, FileShare.None);
        data.SaveTo(stream);
    }

    /// <summary>Applies the image backdrop and coordinate transform.</summary>
    /// <param name="canvas">Canvas receiving the transform.</param>
    /// <param name="width">Output image width.</param>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="header">Whether to use the header layout.</param>
    private static void PrepareCanvas(SKCanvas canvas, int width, bool dark, bool header)
    {
        canvas.Clear(header ? SKColor.Parse(dark ? DarkBackdrop : White) : SKColors.Transparent);
        if (header)
        {
            canvas.Translate(HeaderOffsetX, HeaderOffsetY);
        }
        else
        {
            canvas.Scale(width / CanvasScaleBase);
        }
    }

    /// <summary>Draws the foundation and waveform mark.</summary>
    /// <param name="canvas">Canvas receiving the mark.</param>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <param name="header">Whether the mark belongs to a header layout.</param>
    private static void DrawSymbol(SKCanvas canvas, bool dark, bool mono, bool header)
    {
        var solidColor = GetPngFoundationColor(dark, mono);
        using var paint = new SKPaint { IsAntialias = true, Color = SKColor.Parse(solidColor) };
        if (mono)
        {
            paint.Color = paint.Color.WithAlpha(MonoFillAlpha);
        }

        SKRect foundation = new(FoundationLeft, FoundationTop, FoundationRight, FoundationBottom);
        canvas.DrawRoundRect(foundation, FoundationRadius, FoundationRadius, paint);
        paint.Color = SKColor.Parse(GetPngBorderColor(dark, mono));
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = FoundationStrokeWidth;
        canvas.DrawRoundRect(foundation, FoundationRadius, FoundationRadius, paint);

        using var path = SKPath.ParseSvgPathData(Wave);
        using var gradient = SKShader.CreateLinearGradient(
            new(GradientStartX, GradientStartY),
            new(GradientEndX, GradientEndY),
            [SKColor.Parse(GradientStart), SKColor.Parse(GradientMiddleColor), SKColor.Parse(GradientEnd)],
            [0F, GradientMiddle, 1F],
            SKShaderTileMode.Clamp);
        paint.Shader = mono ? null : gradient;
        paint.StrokeWidth = WaveStrokeWidth;
        paint.StrokeCap = SKStrokeCap.Round;
        paint.StrokeJoin = SKStrokeJoin.Round;
        canvas.DrawPath(path, paint);

        if (!header)
        {
            return;
        }

        canvas.Translate(-HeaderOffsetX, -HeaderOffsetY);
    }

    /// <summary>Returns the PNG foundation fill color.</summary>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <returns>The foundation fill color.</returns>
    private static string GetPngFoundationColor(bool dark, bool mono)
    {
        if (mono)
        {
            return dark ? White : Black;
        }

        return dark ? DarkFoundation : LightFoundation;
    }

    /// <summary>Returns the PNG foundation border color.</summary>
    /// <param name="dark">Whether to use the dark palette.</param>
    /// <param name="mono">Whether to use a monochrome mark.</param>
    /// <returns>The foundation border color.</returns>
    private static string GetPngBorderColor(bool dark, bool mono)
    {
        if (mono)
        {
            return dark ? White : Black;
        }

        return dark ? DarkBorder : LightBorder;
    }

    /// <summary>Draws the product title and tagline on a header image.</summary>
    /// <param name="canvas">Canvas receiving the text.</param>
    /// <param name="dark">Whether to use the dark palette.</param>
    private static void DrawTypography(SKCanvas canvas, bool dark)
    {
        using var paint = new SKPaint { IsAntialias = true, Color = SKColor.Parse(dark ? White : LightForeground) };
        using var boldTypeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
        using var primaryFont = new SKFont(boldTypeface, PrimaryLabelSize);
        canvas.DrawText("RPF", PrimaryLabelX, PrimaryLabelY, SKTextAlign.Left, primaryFont, paint);
        primaryFont.Size = ProductLabelSize;
        canvas.DrawText(Product, PrimaryLabelX, ProductLabelY, SKTextAlign.Left, primaryFont, paint);
        using var regularTypeface = SKTypeface.FromFamilyName("Segoe UI");
        using var taglineFont = new SKFont(regularTypeface, TaglineLabelSize);
        canvas.DrawText(Tagline, TaglineLabelX, TaglineLabelY, SKTextAlign.Left, taglineFont, paint);
    }
}
