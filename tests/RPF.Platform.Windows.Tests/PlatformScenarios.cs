// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Platform.Windows.Tests;

/// <summary>Reads the input languages, the system fonts, a native cursor and a color conversion and describes them as text.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
internal static partial class PlatformScenarios
{
    /// <summary>The <c>IDC_ARROW</c> cursor.</summary>
    private const int ArrowCursor = 32_512;

    /// <summary>The <c>IDC_IBEAM</c> cursor.</summary>
    private const int IBeamCursor = 32_513;

    /// <summary>The width of the bitmap of the color conversion.</summary>
    private const int Width = 4;

    /// <summary>The height of the bitmap of the color conversion.</summary>
    private const int Height = 2;

    /// <summary>The bytes in a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The resolution of the bitmap of the color conversion.</summary>
    private const double Dpi = 96;

    /// <summary>The offset of the green channel in a pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The divisor of the red channel.</summary>
    private const int RedDivisor = 2;

    /// <summary>The step of a channel between two pixels.</summary>
    private const int ChannelStep = 30;

    /// <summary>The number of fractional digits that sizes are written with.</summary>
    private const string SizeFormat = "0.###";

    /// <summary>Runs the scenarios of the input languages, the system fonts, the native cursor and the color conversion.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        Capture("languages", lines, RunLanguages);
        Capture("fonts", lines, RunFonts);
        Capture("cursor", lines, RunCursor);
        Capture("color", lines, RunColor);
        return lines;
    }

    /// <summary>Runs a group of observations and records the exception that stops it.</summary>
    /// <param name="name">The name of the group.</param>
    /// <param name="lines">Receives the lines.</param>
    /// <param name="group">The group.</param>
    private static void Capture(string name, List<string> lines, Action<List<string>> group)
    {
        try
        {
            group(lines);
        }
        catch (Exception exception)
        {
            lines.Add($"{name}: {exception.GetType().Name} {exception.HResult:X8}");
        }
    }

    /// <summary>Describes the input languages.</summary>
    /// <param name="lines">Receives the lines.</param>
    private static void RunLanguages(List<string> lines)
    {
        var manager = InputLanguageManager.Current;
        lines.Add($"languages current: {manager.CurrentInputLanguage.Name}");
        StringBuilder available = new();
        if (manager.AvailableInputLanguages is { } languages)
        {
            foreach (var language in languages)
            {
                _ = available.Append(((CultureInfo)language).Name).Append(',');
            }
        }

        lines.Add($"languages available: {available}");
        var element = new FrameworkElement();
        lines.Add($"languages element: {InputLanguageManager.GetInputLanguage(element)?.Name}");
        InputLanguageManager.SetInputLanguage(element, new("de-DE"));
        lines.Add($"languages element set: {InputLanguageManager.GetInputLanguage(element).Name}");
        lines.Add($"languages restore: {manager.ReportInputLanguageChanging(new("fr-FR"), new("en-US"))}");
    }

    /// <summary>Describes the fonts of the system.</summary>
    /// <param name="lines">Receives the lines.</param>
    private static void RunFonts(List<string> lines)
    {
        lines.Add(Font("fonts caption", SystemFonts.CaptionFontFamily, SystemFonts.CaptionFontSize, SystemFonts.CaptionFontStyle, SystemFonts.CaptionFontWeight));
        lines.Add($"fonts caption decorations: {SystemFonts.CaptionFontTextDecorations.Count}");
        lines.Add(Font("fonts icon", SystemFonts.IconFontFamily, SystemFonts.IconFontSize, SystemFonts.IconFontStyle, SystemFonts.IconFontWeight));
        lines.Add(Font("fonts menu", SystemFonts.MenuFontFamily, SystemFonts.MenuFontSize, SystemFonts.MenuFontStyle, SystemFonts.MenuFontWeight));
        lines.Add(Font("fonts message", SystemFonts.MessageFontFamily, SystemFonts.MessageFontSize, SystemFonts.MessageFontStyle, SystemFonts.MessageFontWeight));
        lines.Add(Font("fonts small caption", SystemFonts.SmallCaptionFontFamily, SystemFonts.SmallCaptionFontSize, SystemFonts.SmallCaptionFontStyle, SystemFonts.SmallCaptionFontWeight));
        lines.Add(Font("fonts status", SystemFonts.StatusFontFamily, SystemFonts.StatusFontSize, SystemFonts.StatusFontStyle, SystemFonts.StatusFontWeight));
        lines.Add($"fonts keys: {SystemFonts.CaptionFontSizeKey} {SystemFonts.MessageFontFamilyKey} {SystemFonts.StatusFontWeightKey}");
        lines.Add($"fonts other keys: {SystemParameters.BorderWidthKey} {SystemColors.ActiveBorderBrushKey}");
    }

    /// <summary>Describes one font of the system.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="family">The family.</param>
    /// <param name="size">The size.</param>
    /// <param name="style">The style.</param>
    /// <param name="weight">The weight.</param>
    /// <returns>The line.</returns>
    private static string Font(string name, FontFamily family, double size, FontStyle style, FontWeight weight) =>
        $"{name}: {family.Source} {size.ToString(SizeFormat, CultureInfo.InvariantCulture)} {style} {weight}";

    /// <summary>Describes cursors made from native handles.</summary>
    /// <param name="lines">Receives the lines.</param>
    private static void RunCursor(List<string> lines)
    {
        foreach (var (name, id) in new (string Name, int Id)[] { ("arrow", ArrowCursor), ("ibeam", IBeamCursor) })
        {
            using var safe = new CursorHandle(NativeMethods.LoadCursor(0, id));
            var cursor = CursorInteropHelper.Create(safe);
            lines.Add($"cursor {name}: {cursor.GetType().Name} {cursor}");
        }
    }

    /// <summary>Converts a bitmap between profiles.</summary>
    /// <param name="lines">Receives the lines.</param>
    private static void RunColor(List<string> lines)
    {
        var pixels = new byte[Width * Height * PixelBytes];
        for (var i = 0; i < pixels.Length; i += PixelBytes)
        {
            pixels[i] = (byte)(i * ChannelStep / PixelBytes);
            pixels[i + GreenOffset] = (byte)((pixels.Length - i) * ChannelStep / PixelBytes);
            pixels[i + RedOffset] = (byte)(i * ChannelStep / (PixelBytes * RedDivisor));
            pixels[i + AlphaOffset] = byte.MaxValue;
        }

        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * PixelBytes);
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "spool", "drivers", "color");
        var srgb = new Uri(Path.Combine(folder, "sRGB Color Space Profile.icm"));
        var cmyk = new Uri(Path.Combine(folder, "RSWOP.icm"));
        Convert("color srgb to srgb", source, new(srgb), new(srgb), lines);
        Convert("color default to srgb", source, new(PixelFormats.Bgra32), new(srgb), lines);
        Convert("color srgb to default", source, new(srgb), new(PixelFormats.Bgra32), lines);
        Convert("color srgb to cmyk", source, new(srgb), new(cmyk), lines);
        Convert("color cmyk to srgb", source, new(cmyk), new(srgb), lines);
    }

    /// <summary>Converts a bitmap and describes the result, or the exception.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="source">The bitmap.</param>
    /// <param name="from">The source color context.</param>
    /// <param name="to">The destination color context.</param>
    /// <param name="lines">Receives the line.</param>
    private static void Convert(string name, BitmapSource source, ColorContext from, ColorContext to, List<string> lines)
    {
        InteropScenarios.Describe(name, () => new ColorConvertedBitmap(source, from, to, PixelFormats.Bgra32), lines);
    }

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Loads a cursor of the system.</summary>
        /// <param name="instance">The module, or zero for the system.</param>
        /// <param name="name">The identifier of the cursor.</param>
        /// <returns>The cursor.</returns>
        [LibraryImport("user32.dll", EntryPoint = "LoadCursorW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint LoadCursor(nint instance, nint name);
    }

    /// <summary>Wraps a native cursor handle that the system owns.</summary>
    private sealed class CursorHandle : SafeHandle
    {
        /// <summary>Initializes a new instance of the <see cref="CursorHandle"/> class.</summary>
        /// <param name="cursor">The cursor handle.</param>
        internal CursorHandle(nint cursor)
            : base(0, false) => SetHandle(cursor);

        /// <inheritdoc/>
        public override bool IsInvalid => handle == 0;

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => true;
    }
}
