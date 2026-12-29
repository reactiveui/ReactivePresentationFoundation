// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Buffers.Binary;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies how the answers of GetSystemMetrics, SystemParametersInfo and the logical fonts of Windows map to the values of WPF. The
/// calls themselves are made by a source that runs on Windows only, which these tests do not run.
/// </summary>
public sealed class WindowsMetricMappingTests
{
    /// <summary>The resolution of a display scaled to 150 percent.</summary>
    private const int ScaledDpi = 144;

    /// <summary>The standard resolution.</summary>
    private const int StandardDpi = 96;

    /// <summary>A width in pixels on the scaled display.</summary>
    private const int ScaledPixels = 1920;

    /// <summary>The width of the scaled display in device-independent units.</summary>
    private const double ScaledUnits = 1280;

    /// <summary>The family of the message font of Windows.</summary>
    private const string SegoeUi = "Segoe UI";

    /// <summary>The offset of the face name in a LOGFONTW.</summary>
    private const int FaceNameOffset = 28;

    /// <summary>The offset of the weight in a LOGFONTW.</summary>
    private const int WeightOffset = 16;

    /// <summary>The offset of lfItalic in a LOGFONTW.</summary>
    private const int ItalicOffset = 20;

    /// <summary>The offset of lfUnderline in a LOGFONTW.</summary>
    private const int UnderlineOffset = 21;

    /// <summary>The offset of lfStrikeOut in a LOGFONTW.</summary>
    private const int StrikeOutOffset = 22;

    /// <summary>The offset of lfCaptionFont in a NONCLIENTMETRICSW.</summary>
    private const int CaptionOffset = 24;

    /// <summary>The offset of lfSmCaptionFont in a NONCLIENTMETRICSW.</summary>
    private const int SmallCaptionOffset = 124;

    /// <summary>The offset of lfMenuFont in a NONCLIENTMETRICSW.</summary>
    private const int MenuOffset = 224;

    /// <summary>The offset of lfStatusFont in a NONCLIENTMETRICSW.</summary>
    private const int StatusOffset = 316;

    /// <summary>The offset of lfMessageFont in a NONCLIENTMETRICSW.</summary>
    private const int MessageOffset = 408;

    /// <summary>The wheel scroll lines the tests report.</summary>
    private const int WheelLines = 3;

    /// <summary>The hover width the tests report, in pixels at 150 percent.</summary>
    private const int HoverPixels = 6;

    /// <summary>The hover width in device-independent units.</summary>
    private const double HoverUnits = 4;

    /// <summary>The caret width the tests report, in pixels.</summary>
    private const int CaretPixels = 2;

    /// <summary>The weight of a bold font.</summary>
    private const int BoldWeight = 700;

    /// <summary>The weight of a normal font.</summary>
    private const int NormalWeight = 400;

    /// <summary>The height of the message font of Windows in pixels at the standard resolution.</summary>
    private const int MessageHeight = -12;

    /// <summary>The height of a larger font in pixels.</summary>
    private const int LargeHeight = -18;

    /// <summary>The size of the message font of Windows in device-independent units.</summary>
    private const double MessageSize = 12;

    /// <summary>The size WPF uses when the resolution of the system is not known.</summary>
    private const double FallbackSize = 11;

    /// <summary>The size of the larger font on the scaled display.</summary>
    private const double LargeSizeScaled = 12;

    /// <summary>The time GetCaretBlinkTime answers with, in milliseconds.</summary>
    private const uint BlinkTime = 530;

    /// <summary>Verifies nonclient field offsets and DPI conversion independently of native settings.</summary>
    /// <param name="metric">The dimension.</param>
    /// <param name="offset">Its independently specified NONCLIENTMETRICSW byte offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SystemMetric.BorderWidth, 4U)]
    [Arguments(SystemMetric.ScrollWidth, 8U)]
    [Arguments(SystemMetric.ScrollHeight, 12U)]
    [Arguments(SystemMetric.CaptionWidth, 16U)]
    [Arguments(SystemMetric.CaptionHeight, 20U)]
    [Arguments(SystemMetric.SmallCaptionWidth, 116U)]
    [Arguments(SystemMetric.SmallCaptionHeight, 120U)]
    [Arguments(SystemMetric.MenuWidth, 216U)]
    [Arguments(SystemMetric.MenuHeight, 220U)]
    public async Task NonClientDimensionsReadTheirOwnField(SystemMetric metric, uint offset)
    {
        var buffer = new byte[WindowsMetricMapping.NonClientMetricsSize];
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan((int)offset), ScaledPixels);
        await Assert.That(WindowsMetricMapping.TryGetCall(metric, out var call)).IsTrue();
        await Assert.That(call.Kind).IsEqualTo(WindowsMetricKind.NonClientPixels);
        await Assert.That(call.Code).IsEqualTo(offset);
        await Assert.That(WindowsMetricMapping.TryReadNonClientDimension(buffer, call.Code, ScaledDpi, out var scaled)).IsTrue();
        await Assert.That(scaled).IsEqualTo(ScaledUnits);
        await Assert.That(WindowsMetricMapping.TryReadNonClientDimension(buffer, call.Code, 0, out var unscaled)).IsTrue();
        await Assert.That(unscaled).IsEqualTo(ScaledPixels);
        await Assert.That(WindowsMetricMapping.TryReadNonClientDimension(buffer.AsSpan(0, (int)offset), call.Code, ScaledDpi, out _)).IsFalse();
        await Assert.That(WindowsMetricMapping.TryReadNonClientDimension(buffer, uint.MaxValue, ScaledDpi, out _)).IsFalse();
    }

    /// <summary>Verifies the window and scroll dimensions use distinct Win32 metrics and DPI conversion.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="code">The expected Win32 index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SystemMetric.WindowCaptionHeight, 4U)]
    [Arguments(SystemMetric.ThickHorizontalBorderHeight, 46U)]
    [Arguments(SystemMetric.ThickVerticalBorderWidth, 45U)]
    [Arguments(SystemMetric.ResizeFrameHorizontalBorderHeight, 33U)]
    [Arguments(SystemMetric.ResizeFrameVerticalBorderWidth, 32U)]
    [Arguments(SystemMetric.HorizontalScrollBarThumbWidth, 10U)]
    [Arguments(SystemMetric.VerticalScrollBarWidth, 2U)]
    public async Task WindowDimensionsUseScaledPixelMetrics(SystemMetric metric, uint code)
    {
        await Assert.That(WindowsMetricMapping.TryGetCall(metric, out var call)).IsTrue();
        await Assert.That(call.Code).IsEqualTo(code);
        await Assert.That(call.Kind).IsEqualTo(WindowsMetricKind.Pixels);
        await Assert.That(WindowsMetricMapping.ToValue(call.Kind, ScaledPixels, ScaledDpi)).IsEqualTo(ScaledUnits);
    }

    /// <summary>Verifies the metrics that GetSystemMetrics answers map to lengths in device-independent units or to switches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemMetricsMapToLengthsAndSwitches()
    {
        var hasWidth = WindowsMetricMapping.TryGetCall(SystemMetric.PrimaryScreenWidth, out var width);
        var hasSwap = WindowsMetricMapping.TryGetCall(SystemMetric.SwapButtons, out var swap);
        var hasDrag = WindowsMetricMapping.TryGetCall(SystemMetric.MinimumHorizontalDragDistance, out var drag);

        await Assert.That(hasWidth && hasSwap && hasDrag).IsTrue();
        WindowsMetricCall expectedCall = new(WindowsMetricKind.Pixels, WindowsMetricMapping.SM.CXScreen);
        await Assert.That(width).IsEqualTo(expectedCall);
        await Assert.That(drag.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CXDrag);
        await Assert.That(WindowsMetricMapping.ToValue(width.Kind, ScaledPixels, ScaledDpi)).IsEqualTo(ScaledUnits);
        await Assert.That(WindowsMetricMapping.ToValue(width.Kind, ScaledPixels, 0)).IsEqualTo(ScaledPixels);
        await Assert.That(WindowsMetricMapping.ToValue(swap.Kind, ScaledPixels, ScaledDpi)).IsEqualTo(1);
        await Assert.That(WindowsMetricMapping.ToValue(swap.Kind, 0, ScaledDpi)).IsEqualTo(0);
    }

    /// <summary>Verifies the settings that SystemParametersInfo answers map to numbers, lengths and switches, and the caret width is not scaled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParametersMapToNumbersLengthsAndSwitches()
    {
        _ = WindowsMetricMapping.TryGetCall(SystemMetric.WheelScrollLines, out var lines);
        _ = WindowsMetricMapping.TryGetCall(SystemMetric.MouseHoverWidth, out var hover);
        _ = WindowsMetricMapping.TryGetCall(SystemMetric.MenuAnimation, out var animation);
        _ = WindowsMetricMapping.TryGetCall(SystemMetric.CaretWidth, out var caret);

        await Assert.That(lines.Code).IsEqualTo(WindowsMetricMapping.SPI.GetWheelScrollLines);
        await Assert.That(WindowsMetricMapping.ToValue(lines.Kind, WheelLines, ScaledDpi)).IsEqualTo(WheelLines);
        await Assert.That(WindowsMetricMapping.ToValue(hover.Kind, HoverPixels, ScaledDpi)).IsEqualTo(HoverUnits);
        await Assert.That(WindowsMetricMapping.ToValue(animation.Kind, -1, ScaledDpi)).IsEqualTo(1);
        await Assert.That(WindowsMetricMapping.ToValue(caret.Kind, CaretPixels, ScaledDpi)).IsEqualTo(CaretPixels);
    }

    /// <summary>Verifies the metrics that have a call of their own, and the ones Windows has no call for, are not mapped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpecialAndUnknownMetricsHaveNoSimpleCall()
    {
        await Assert.That(WindowsMetricMapping.TryGetCall(SystemMetric.WorkAreaWidth, out _)).IsFalse();
        await Assert.That(WindowsMetricMapping.TryGetCall(SystemMetric.DoubleClickTime, out _)).IsFalse();
        await Assert.That(WindowsMetricMapping.TryGetCall(SystemMetric.CaretBlinkTime, out _)).IsFalse();
        await Assert.That(WindowsMetricMapping.TryGetCall(SystemMetric.MinimizeAnimation, out _)).IsFalse();
    }

    /// <summary>Verifies the caret blink time maps an answer of all ones to a caret that does not blink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretBlinkTimeOfAllOnesMeansNoBlink()
    {
        await Assert.That(WindowsMetricMapping.ToCaretBlinkTime(uint.MaxValue)).IsEqualTo(0);
        await Assert.That(WindowsMetricMapping.ToCaretBlinkTime(BlinkTime)).IsEqualTo(BlinkTime);
    }

    /// <summary>Verifies a logical font maps its name, its size with the integer arithmetic of WPF, its weight and its flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalFontMapsToTheFont()
    {
        var logFont = LogFont(SegoeUi, MessageHeight, BoldWeight, italic: true, underline: true, strikeOut: false);

        var parsed = WindowsMetricMapping.TryReadLogFont(logFont, StandardDpi, out var font);

        await Assert.That(parsed).IsTrue();
        await Assert.That(font.Family).IsEqualTo(SegoeUi);
        await Assert.That(font.Size).IsEqualTo(MessageSize);
        await Assert.That(font.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(font.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(font.IsUnderlined).IsTrue();
        await Assert.That(font.IsStrikethrough).IsFalse();
    }

    /// <summary>Verifies the size follows the resolution of the system, and an unknown resolution gives the fallback size of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontSizeFollowsTheResolution()
    {
        var logFont = LogFont(SegoeUi, LargeHeight, NormalWeight, italic: false, underline: false, strikeOut: false);

        _ = WindowsMetricMapping.TryReadLogFont(logFont, ScaledDpi, out var scaled);
        _ = WindowsMetricMapping.TryReadLogFont(logFont, 0, out var unknown);

        await Assert.That(scaled.Size).IsEqualTo(LargeSizeScaled);
        await Assert.That(unknown.Size).IsEqualTo(FallbackSize);
    }

    /// <summary>Verifies a logical font with no name or too few bytes gives no font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalFontWithoutNameGivesNoFont()
    {
        var unnamed = LogFont(string.Empty, MessageHeight, NormalWeight, italic: false, underline: false, strikeOut: false);

        await Assert.That(WindowsMetricMapping.TryReadLogFont(unnamed, StandardDpi, out _)).IsFalse();
        await Assert.That(WindowsMetricMapping.TryReadLogFont(unnamed.AsSpan(0, FaceNameOffset), StandardDpi, out _)).IsFalse();
    }

    /// <summary>Verifies each font of the non-client metrics is read from its own place in the structure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonClientMetricsHoldOneFontPerRole()
    {
        var metrics = new byte[WindowsMetricMapping.NonClientMetricsSize];
        (SystemFontRole Role, string Name, int Offset)[] fonts =
        [
            (SystemFontRole.Caption, "Caption Face", CaptionOffset),
            (SystemFontRole.SmallCaption, "Small Face", SmallCaptionOffset),
            (SystemFontRole.Menu, "Menu Face", MenuOffset),
            (SystemFontRole.Status, "Status Face", StatusOffset),
            (SystemFontRole.Message, "Message Face", MessageOffset),
        ];
        foreach (var (_, name, offset) in fonts)
        {
            LogFont(name, MessageHeight, NormalWeight, italic: false, underline: false, strikeOut: false).CopyTo(metrics, offset);
        }

        foreach (var (role, name, _) in fonts)
        {
            var parsed = WindowsMetricMapping.TryReadNonClientFont(metrics, role, StandardDpi, out var font);

            await Assert.That(parsed).IsTrue();
            await Assert.That(font.Family).IsEqualTo(name);
        }

        await Assert.That(WindowsMetricMapping.TryReadNonClientFont(metrics.AsSpan(0, FaceNameOffset), SystemFontRole.Message, StandardDpi, out _)).IsFalse();
    }

    /// <summary>Builds a LOGFONTW structure.</summary>
    /// <param name="face">The face name.</param>
    /// <param name="height">The height.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="italic">Whether the font is italic.</param>
    /// <param name="underline">Whether the font is underlined.</param>
    /// <param name="strikeOut">Whether the font is struck through.</param>
    /// <returns>The bytes of the structure.</returns>
    private static byte[] LogFont(string face, int height, int weight, bool italic, bool underline, bool strikeOut)
    {
        var bytes = new byte[WindowsMetricMapping.LogFontSize];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, height);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(WeightOffset), weight);
        bytes[ItalicOffset] = italic ? (byte)1 : (byte)0;
        bytes[UnderlineOffset] = underline ? (byte)1 : (byte)0;
        bytes[StrikeOutOffset] = strikeOut ? (byte)1 : (byte)0;
        _ = Encoding.Unicode.GetBytes(face, bytes.AsSpan(FaceNameOffset));
        return bytes;
    }
}
#endif
