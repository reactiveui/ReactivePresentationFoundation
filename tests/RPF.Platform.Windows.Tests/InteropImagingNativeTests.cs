// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Tests;

/// <summary>Runs native bitmaps, icons and memory sections through <c>Imaging</c> on Windows and compares the result with the lines that genuine WPF 11 on Windows wrote for the same source.</summary>
public sealed class InteropImagingNativeTests
{
    /// <summary>What genuine WPF wrote for <see cref="InteropScenarios.RunImaging"/> on Windows 11 with .NET 10.0 Windows Desktop.</summary>
    private static readonly string[] Expected =
    [
        "hbitmap all: Bgra32 4x3 dpi 96/96 frozen=False bytes=0078C8802878C8805078C8807878C880003CC880283CC880503CC880783CC8800000C8802800C8805000C8807800C880",
        "hbitmap part: Bgra32 2x2 dpi 96/96 frozen=False bytes=283CC880503CC8802800C8805000C880",
        "hbitmap scaled: Bgra32 2x2 dpi 96/96 frozen=False bytes=1363C7806363C7801309C7806309C780",
        "hbitmap rotated: Bgra32 3x4 dpi 96/96 frozen=False bytes=0000C880003CC8800078C8802800C880283CC8802878C8805000C880503CC8805078C8807800C880783CC8807878C880",
        "hbitmap width: ArgumentException 80070057",
        "hbitmap height: ArgumentException 80070057",
        "hbitmap rotated 180: Bgra32 4x3 dpi 96/96 frozen=False bytes=7800C8805000C8802800C8800000C880783CC880503CC880283CC880003CC8807878C8805078C8802878C8800078C880",
        "hbitmap rotated 270: Bgra32 3x4 dpi 96/96 frozen=False bytes=7878C880783CC8807800C8805078C880503CC8805000C8802878C880283CC8802800C8800078C880003CC8800000C880",
        "hbitmap outside: ArgumentException 80070057",
        "hbitmap24 all: Bgr24 4x3 dpi 96/96 frozen=False bytes=0078C82878C85078C87878C8003CC8283CC8503CC8783CC80000C82800C85000C87800C8",
        "hbitmap24 scaled: Bgr24 2x2 dpi 96/96 frozen=False bytes=1464C86464C8140AC8640AC8",
        "hbitmap8 all: Indexed8 4x3 dpi 96/96 frozen=False bytes=08090A0B0405060700010203 palette=256 #FF00FF00 #FF0AF501 #FF14EB02",
        "hbitmap8 part: Indexed8 2x2 dpi 96/96 frozen=False bytes=05060102 palette=256 #FF00FF00 #FF0AF501 #FF14EB02",
        "ddb all: Bgra32 4x3 dpi 96/96 frozen=False bytes=0000C8802800C8805000C8807800C880003CC880283CC880503CC880783CC8800078C8802878C8805078C8807878C880",
        "hicon all: Bgra32 4x3 dpi 96/96 frozen=False bytes=0078C8802878C8805078C8807878C880003CC880283CC880503CC880783CC8800000C8802800C8805000C8807800C880",
        "hicon part: Bgra32 2x2 dpi 96/96 frozen=False bytes=2878C8805078C880283CC880503CC880",
        "section type: InteropBitmap",
        "section bgr32: Bgr32 4x3 dpi 96/96 frozen=False bytes=0000C8802800C8805000C8807800C880003CC880283CC880503CC880783CC8800078C8802878C8805078C8807878C880",
        "section after write: Bgr32 4x3 dpi 96/96 frozen=False bytes=AB00C8802800C8805000C8807800C880003CC880283CC880503CC880783CC8800078C8802878C8805078C8807878C880",
        "section after invalidate: Bgr32 4x3 dpi 96/96 frozen=False bytes=AB00C8802800C8805000C8807800C880003CC880283CC880503CC880783CC8800078C8802878C8805078C8807878C880",
        "section offset: Pbgra32 4x2 dpi 96/96 frozen=False bytes=003CC880283CC880503CC880783CC8800078C8802878C8805078C8807878C880",
        "hbitmap zero: ArgumentNullException 80004003",
        "hicon zero: ArgumentNullException 80004003",
        "section zero: ArgumentNullException 80004003",
        "hbitmap invalid: COMException 88982F94",
    ];

    /// <summary>The lines of RPF equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ImagingMatchesGenuineWpf()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Native bitmaps run only on Windows.");
        }

        var lines = await Task.Run(InteropScenarios.RunImaging);

        await Assert.That(lines).IsEquivalentTo(Expected);
    }
}
