// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF

namespace RPF.Presentation.Tests;

/// <summary>Verifies the reading of the font strings and the settings files of the Linux desktops.</summary>
public sealed class DesktopFontStringsTests
{
    /// <summary>The largest difference between two sizes that are the same size.</summary>
    private const double SizeTolerance = 0.000001;

    /// <summary>The size of a font of 10 points in device-independent units.</summary>
    private const double TenPoints = 10 * 4.0 / 3;

    /// <summary>The size of a font of 10.5 points in device-independent units.</summary>
    private const double TenAndAHalfPoints = 10.5 * 4.0 / 3;

    /// <summary>The size of a font given as 14 pixels.</summary>
    private const double FourteenPixels = 14;

    /// <summary>The Qt 6 weight of a semi-bold font.</summary>
    private const int QtSixDemiBold = 600;

    /// <summary>The weight Qt 5 gives a bold font.</summary>
    private const int QtFiveBold = 75;

    /// <summary>The weight Qt 5 gives a normal font.</summary>
    private const int QtFiveNormal = 50;

    /// <summary>A Pango description with a family of several words, a weight, a slant and a size in points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PangoDescriptionGivesFamilyWeightSlantAndSize()
    {
        var parsed = DesktopFontStrings.TryParsePango("Source Sans Pro Semi-Bold Italic 10", 1, out var font);

        await Assert.That(parsed).IsTrue();
        await Assert.That(font.Family).IsEqualTo("Source Sans Pro");
        await Assert.That(font.Weight).IsEqualTo(FontWeights.SemiBold);
        await Assert.That(font.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(font.Size).IsEqualTo(TenPoints).Within(SizeTolerance);
    }

    /// <summary>A Pango description with a fractional size, a pixel size and a family list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PangoSizesAreInPointsOrPixels()
    {
        _ = DesktopFontStrings.TryParsePango("Noto Sans 10.5", 1, out var points);
        _ = DesktopFontStrings.TryParsePango("Noto Sans 14px", 1, out var pixels);
        _ = DesktopFontStrings.TryParsePango("Noto Sans,Arial Bold 10", 1, out var list);

        await Assert.That(points.Size).IsEqualTo(TenAndAHalfPoints).Within(SizeTolerance);
        await Assert.That(pixels.Size).IsEqualTo(FourteenPixels);
        await Assert.That(list.Family).IsEqualTo("Noto Sans");
        await Assert.That(list.Weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>A text that is not a font description gives no font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PangoTextWithoutFamilyOrSizeGivesNoFont()
    {
        await Assert.That(DesktopFontStrings.TryParsePango(null, 1, out _)).IsFalse();
        await Assert.That(DesktopFontStrings.TryParsePango("  ", 1, out _)).IsFalse();
        await Assert.That(DesktopFontStrings.TryParsePango("Cantarell", 1, out _)).IsFalse();
        await Assert.That(DesktopFontStrings.TryParsePango("Cantarell big", 1, out _)).IsFalse();
        await Assert.That(DesktopFontStrings.TryParsePango("Cantarell 0", 1, out _)).IsFalse();
    }

    /// <summary>A Qt font string gives the family, the size, the weight and the flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QtStringGivesFamilySizeWeightAndFlags()
    {
        var parsed = DesktopFontStrings.TryParseQt("Noto Sans,10,-1,5,75,1,1,1,0,0", out var font);

        await Assert.That(parsed).IsTrue();
        await Assert.That(font.Family).IsEqualTo("Noto Sans");
        await Assert.That(font.Size).IsEqualTo(TenPoints).Within(SizeTolerance);
        await Assert.That(font.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(font.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(font.IsUnderlined).IsTrue();
        await Assert.That(font.IsStrikethrough).IsTrue();
    }

    /// <summary>The weights of Qt 5 map to the nearest weight and the ones of Qt 6 are the weights of OpenType.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QtWeightsMapToOpenTypeWeights()
    {
        await Assert.That(DesktopFontStrings.QtWeight(QtFiveNormal)).IsEqualTo(FontWeights.Normal);
        await Assert.That(DesktopFontStrings.QtWeight(QtFiveBold)).IsEqualTo(FontWeights.Bold);
        await Assert.That(DesktopFontStrings.QtWeight(QtSixDemiBold)).IsEqualTo(FontWeights.SemiBold);
    }

    /// <summary>A Qt string without a point size uses the pixel size, and one without any size gives no font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QtStringUsesPixelSizeWhenThereIsNoPointSize()
    {
        _ = DesktopFontStrings.TryParseQt("Noto Sans,-1,14,5,50,0,0,0,0,0", out var font);

        await Assert.That(font.Size).IsEqualTo(FourteenPixels);
        await Assert.That(DesktopFontStrings.TryParseQt("Noto Sans,-1,-1,5,50,0,0,0,0,0", out _)).IsFalse();
        await Assert.That(DesktopFontStrings.TryParseQt(string.Empty, out _)).IsFalse();
    }

    /// <summary>A settings file gives its keys by group, ignores comments and lets a later line win.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingsFileGivesKeysByGroup()
    {
        var file = DesktopIniFile.Parse("# comment\n[KDE]\nDoubleClickInterval=400\n; other\n[General]\nfont = Noto Sans,10\r\n[KDE]\nDoubleClickInterval=500\nStartDragDist=4\n");

        await Assert.That(file.Get("KDE", "DoubleClickInterval")).IsEqualTo("500");
        await Assert.That(file.Get("KDE", "StartDragDist")).IsEqualTo("4");
        await Assert.That(file.Get("General", "font")).IsEqualTo("Noto Sans,10");
        await Assert.That(file.Get("General", "missing")).IsNull();
        await Assert.That(file.Get("Missing", "font")).IsNull();
    }
}
#endif
