// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs the input languages, the system fonts, a native cursor and a color conversion on Windows and compares them with genuine WPF 11 and with what Windows reports.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed partial class PlatformNativeTests
{
    /// <summary>The size of <c>NONCLIENTMETRICSW</c> on Windows 10 and later.</summary>
    private const int NonClientMetricsSize = 504;

    /// <summary>The size of <c>ICONMETRICSW</c>.</summary>
    private const int IconMetricsSize = 108;

    /// <summary>The size of a <c>LOGFONTW</c>.</summary>
    private const int LogFontSize = 92;

    /// <summary>The offset of the caption font in <c>NONCLIENTMETRICSW</c>.</summary>
    private const int CaptionOffset = 24;

    /// <summary>The offset of the small caption font in <c>NONCLIENTMETRICSW</c>.</summary>
    private const int SmallCaptionOffset = 124;

    /// <summary>The offset of the menu font in <c>NONCLIENTMETRICSW</c>.</summary>
    private const int MenuOffset = 224;

    /// <summary>The offset of the status font in <c>NONCLIENTMETRICSW</c>.</summary>
    private const int StatusOffset = 316;

    /// <summary>The offset of the message font in <c>NONCLIENTMETRICSW</c>.</summary>
    private const int MessageOffset = 408;

    /// <summary>The offset of the font in <c>ICONMETRICSW</c>.</summary>
    private const int IconFontOffset = 16;

    /// <summary>The offset of the weight in a <c>LOGFONTW</c>.</summary>
    private const int WeightOffset = 16;

    /// <summary>The offset of the italic flag in a <c>LOGFONTW</c>.</summary>
    private const int ItalicOffset = 20;

    /// <summary>The offset of the face name in a <c>LOGFONTW</c>.</summary>
    private const int FaceOffset = 28;

    /// <summary>The characters in a face name.</summary>
    private const int FaceCharacters = 32;

    /// <summary>The <c>SPI_GETNONCLIENTMETRICS</c> action.</summary>
    private const uint GetNonClientMetrics = 0x29;

    /// <summary>The <c>SPI_GETICONMETRICS</c> action.</summary>
    private const uint GetIconMetrics = 0x2D;

    /// <summary>The resolution at which the sizes are read.</summary>
    private const uint DefaultDpi = 96;

    /// <summary>The most keyboard layouts that are read.</summary>
    private const int MaximumLayouts = 64;

    /// <summary>The mask of the language identifier in a keyboard layout handle.</summary>
    private const long LanguageMask = 0xFFFF;

    /// <summary>What genuine WPF wrote on Windows 11 with .NET 10.0 Windows Desktop for the lines that do not depend on the machine.</summary>
    private static readonly string[] Expected =
    [
        "languages element: ",
        "languages element set: de-DE",
        "languages restore: True",
        "fonts caption decorations: 0",
        "fonts keys: CaptionFontSize MessageFontFamily StatusFontWeight",
        "fonts other keys: BorderWidth ActiveBorderBrush",
        "cursor arrow: Cursor None",
        "cursor ibeam: Cursor None",
        "color srgb to srgb: Bgra32 4x2 dpi 96/96 frozen=False bytes=00F000FF1ED20FFF3CB41EFF5A962DFF78783CFF965A4BFFB43C5AFFD21E69FF",
        "color default to srgb: Bgra32 4x2 dpi 96/96 frozen=False bytes=00F000FF1ED20FFF3CB41EFF5A962DFF78783CFF965A4BFFB43C5AFFD21E69FF",
        "color srgb to default: Bgra32 4x2 dpi 96/96 frozen=False bytes=00F000FF1ED20FFF3CB41EFF5A962DFF78783CFF965A4BFFB43C5AFFD21E69FF",
        "color srgb to cmyk: FileFormatException 80131537",
        "color cmyk to srgb: FileFormatException 80131537",
    ];

    /// <summary>The lines of RPF equal those of genuine WPF, and the languages and fonts equal what Windows reports.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PlatformMatchesGenuineWpfAndWindows()
    {
        List<string>? lines = null;
        Thread thread = new(() => lines = PlatformScenarios.Run());
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        List<string> expected = [.. Expected];
        expected.InsertRange(0, LanguageLines());
        var fonts = FontLines();
        var decorations = expected.IndexOf("fonts caption decorations: 0");
        expected.InsertRange(decorations + 1, fonts.GetRange(1, fonts.Count - 1));
        expected.Insert(decorations, fonts[0]);
        await Assert.That(lines!.Count).IsEqualTo(expected.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            await Assert.That(lines[i]).IsEqualTo(expected[i]);
        }
    }

    /// <summary>Describes the keyboard layouts the way the scenario does.</summary>
    /// <returns>The lines of the current language and the available languages.</returns>
    private static List<string> LanguageLines()
    {
        var layouts = new nint[MaximumLayouts];
        var count = Math.Min(NativeMethods.GetKeyboardLayoutList(layouts.Length, layouts), layouts.Length);
        StringBuilder available = new();
        for (var i = 0; i < count; i++)
        {
            _ = available.Append(CultureInfo.GetCultureInfo((int)(layouts[i] & LanguageMask)).Name).Append(',');
        }

        var current = CultureInfo.GetCultureInfo((int)(NativeMethods.GetKeyboardLayout(0) & LanguageMask)).Name;
        return [$"languages current: {current}", $"languages available: {available}"];
    }

    /// <summary>Describes the fonts of the system the way the scenario does, from what Windows reports at 96 dots per inch.</summary>
    /// <returns>The lines of the fonts, in the order of the scenario.</returns>
    private static List<string> FontLines()
    {
        var metrics = new byte[NonClientMetricsSize];
        BitConverter.GetBytes(NonClientMetricsSize).CopyTo(metrics, 0);
        Read(GetNonClientMetrics, metrics);
        var icon = new byte[IconMetricsSize];
        BitConverter.GetBytes(IconMetricsSize).CopyTo(icon, 0);
        Read(GetIconMetrics, icon);
        return
        [
            Font("fonts caption", metrics, CaptionOffset),
            Font("fonts icon", icon, IconFontOffset),
            Font("fonts menu", metrics, MenuOffset),
            Font("fonts message", metrics, MessageOffset),
            Font("fonts small caption", metrics, SmallCaptionOffset),
            Font("fonts status", metrics, StatusOffset),
        ];
    }

    /// <summary>Reads a system parameter at 96 dots per inch.</summary>
    /// <param name="action">The parameter.</param>
    /// <param name="buffer">The structure, whose first integer holds its size.</param>
    private static void Read(uint action, byte[] buffer)
    {
        if (NativeMethods.SystemParametersInfoForDpi(action, (uint)buffer.Length, buffer, 0, DefaultDpi) == 0)
        {
            throw new InvalidOperationException("Windows did not report the system parameter.");
        }
    }

    /// <summary>Describes one <c>LOGFONTW</c>.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="bytes">The structure that holds the font.</param>
    /// <param name="offset">The offset of the font in the structure.</param>
    /// <returns>The line.</returns>
    private static string Font(string name, byte[] bytes, int offset)
    {
        var font = bytes.AsSpan(offset, LogFontSize);
        var size = Math.Abs(BitConverter.ToInt32(font));
        var weight = FontWeight.FromOpenTypeWeight(BitConverter.ToInt32(font[WeightOffset..]));
        var style = font[ItalicOffset] != 0 ? "Italic" : "Normal";
        var face = Encoding.Unicode.GetString(font.Slice(FaceOffset, FaceCharacters * sizeof(char))).TrimEnd('\0');
        return $"{name}: {face} {size} {style} {weight}";
    }

    /// <summary>The functions of Windows that the checks call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the keyboard layout of a thread.</summary>
        /// <param name="thread">The thread, or zero for the calling thread.</param>
        /// <returns>The handle of the layout.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetKeyboardLayout(uint thread);

        /// <summary>Gets the keyboard layouts of the user.</summary>
        /// <param name="count">The size of the buffer.</param>
        /// <param name="layouts">Receives the handles.</param>
        /// <returns>The number of layouts.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetKeyboardLayoutList(int count, [Out] nint[] layouts);

        /// <summary>Reads a system parameter at a resolution.</summary>
        /// <param name="action">The parameter.</param>
        /// <param name="size">The size of the structure.</param>
        /// <param name="parameter">The structure.</param>
        /// <param name="flags">The flags.</param>
        /// <param name="dpi">The resolution.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SystemParametersInfoForDpi(uint action, uint size, [In, Out] byte[] parameter, uint flags, uint dpi);
    }
}
