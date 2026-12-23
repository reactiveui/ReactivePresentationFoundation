// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Reads the metrics and the fonts of Windows from the calls WPF makes: GetSystemMetrics and SystemParametersInfo.</summary>
internal sealed class WindowsMetricsSource : ISystemMetricsSource
{
    /// <summary>The number of integers that hold a rectangle.</summary>
    private const int RectIntegers = 4;

    /// <summary>The size of the ANIMATIONINFO structure: its size and the flag that tells whether windows animate.</summary>
    private const int AnimationInfoSize = 8;

    /// <summary>The offset of the left edge in a RECT.</summary>
    private const int Left = 0;

    /// <summary>The offset of the top edge in a RECT.</summary>
    private const int Top = 1;

    /// <summary>The offset of the right edge in a RECT.</summary>
    private const int Right = 2;

    /// <summary>The offset of the bottom edge in a RECT.</summary>
    private const int Bottom = 3;

    /// <inheritdoc/>
    public bool TryGetMetric(SystemMetric metric, out double value)
    {
        value = 0;
        var dpi = GetDpi();
        if (metric is >= SystemMetric.WorkAreaLeft and <= SystemMetric.WorkAreaHeight)
        {
            return TryGetWorkArea(metric, dpi, out value);
        }

        if (TryGetSpecialMetric(metric, out value, out var special))
        {
            return special;
        }

        if (!WindowsMetricMapping.TryGetCall(metric, out var call))
        {
            return false;
        }

        if (call.Kind is WindowsMetricKind.Pixels or WindowsMetricKind.MetricFlag)
        {
            value = WindowsMetricMapping.ToValue(call.Kind, NativeMethods.GetWindowsMetric((int)call.Code), dpi);
            return true;
        }

        return call.Kind == WindowsMetricKind.NonClientPixels
            ? TryGetNonClientDimension(call.Code, dpi, out value)
            : TryGetParameter(call, dpi, out value);
    }

    /// <inheritdoc/>
    public bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
    {
        var dpi = GetDpi();
        font = default;
        Span<byte> buffer = stackalloc byte[WindowsMetricMapping.NonClientMetricsSize];
        buffer.Clear();
        if (role == SystemFontRole.Icon)
        {
            var logFont = buffer[..WindowsMetricMapping.LogFontSize];
            return NativeMethods.GetHighContrastInfo(WindowsMetricMapping.SPI.GetIconTitleLogFont, (uint)logFont.Length, ref MemoryMarshal.GetReference(logFont), 0)
                && WindowsMetricMapping.TryReadLogFont(logFont, dpi, out font);
        }

        // The structure starts with its own size.
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, WindowsMetricMapping.NonClientMetricsSize);
        return NativeMethods.GetHighContrastInfo(WindowsMetricMapping.SPI.GetNonClientMetrics, (uint)buffer.Length, ref MemoryMarshal.GetReference(buffer), 0)
            && WindowsMetricMapping.TryReadNonClientFont(buffer, role, dpi, out font);
    }

    /// <summary>Gets the resolution of the system, which WPF converts pixels with.</summary>
    /// <returns>The dots per inch; zero when Windows does not tell.</returns>
    private static int GetDpi()
    {
        try
        {
            return (int)NativeMethods.GetDpiForSystem();
        }
        catch (EntryPointNotFoundException)
        {
            // Windows before version 1607 has no per-monitor resolution and the one of every desktop is the standard one.
            return WindowsMetricMapping.StandardDpi;
        }
    }

    /// <summary>Reads a metric that has a call of its own.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <param name="answered">True when Windows answered.</param>
    /// <returns>True when the metric has a call of its own, which this method made.</returns>
    private static bool TryGetSpecialMetric(SystemMetric metric, out double value, out bool answered)
    {
        value = 0;
        answered = true;
        if (metric == SystemMetric.DoubleClickTime)
        {
            value = NativeMethods.GetDoubleClickTime();
            return true;
        }

        if (metric == SystemMetric.CaretBlinkTime)
        {
            value = WindowsMetricMapping.ToCaretBlinkTime(NativeMethods.GetCaretBlinkTime());
            return true;
        }

        answered = metric == SystemMetric.MinimizeAnimation && TryGetMinimizeAnimation(out value);
        return metric == SystemMetric.MinimizeAnimation;
    }

    /// <summary>Reads one edge of the work area of the primary screen.</summary>
    /// <param name="metric">The edge or size to read.</param>
    /// <param name="dpi">The resolution of the system.</param>
    /// <param name="value">The value in device-independent units.</param>
    /// <returns>True when Windows answered.</returns>
    private static bool TryGetWorkArea(SystemMetric metric, int dpi, out double value)
    {
        value = 0;
        Span<int> rect = stackalloc int[RectIntegers];
        rect.Clear();
        if (!NativeMethods.GetHighContrastInfo(WindowsMetricMapping.SPI.GetWorkArea, 0, ref MemoryMarshal.GetReference(MemoryMarshal.AsBytes(rect)), 0))
        {
            return false;
        }

        var pixels = metric switch
        {
            SystemMetric.WorkAreaLeft => rect[Left],
            SystemMetric.WorkAreaTop => rect[Top],
            SystemMetric.WorkAreaWidth => rect[Right] - rect[Left],
            _ => rect[Bottom] - rect[Top],
        };
        value = WindowsMetricMapping.ToDeviceIndependent(pixels, dpi);
        return true;
    }

    /// <summary>Reads a dimension from the native nonclient metrics structure.</summary>
    /// <param name="offset">The byte offset of the dimension.</param>
    /// <param name="dpi">The system resolution.</param>
    /// <param name="value">The dimension in device-independent units.</param>
    /// <returns>True when Windows returned the structure and the field was readable.</returns>
    private static bool TryGetNonClientDimension(uint offset, int dpi, out double value)
    {
        value = 0;
        Span<byte> buffer = stackalloc byte[WindowsMetricMapping.NonClientMetricsSize];
        buffer.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, WindowsMetricMapping.NonClientMetricsSize);
        return NativeMethods.GetHighContrastInfo(WindowsMetricMapping.SPI.GetNonClientMetrics, (uint)buffer.Length, ref MemoryMarshal.GetReference(buffer), 0)
            && WindowsMetricMapping.TryReadNonClientDimension(buffer, offset, dpi, out value);
    }

    /// <summary>Reads a setting that SystemParametersInfo answers with an integer or a switch.</summary>
    /// <param name="call">The call.</param>
    /// <param name="dpi">The resolution of the system.</param>
    /// <param name="value">The value in the unit the metric names.</param>
    /// <returns>True when Windows answered.</returns>
    private static bool TryGetParameter(WindowsMetricCall call, int dpi, out double value)
    {
        value = 0;
        Span<int> raw = stackalloc int[1];
        raw.Clear();
        if (!NativeMethods.GetHighContrastInfo(call.Code, 0, ref MemoryMarshal.GetReference(MemoryMarshal.AsBytes(raw)), 0))
        {
            return false;
        }

        value = WindowsMetricMapping.ToValue(call.Kind, raw[0], dpi);
        return true;
    }

    /// <summary>Reads whether windows animate when they are minimized and restored.</summary>
    /// <param name="value">1 when they do, otherwise 0.</param>
    /// <returns>True when Windows answered.</returns>
    private static bool TryGetMinimizeAnimation(out double value)
    {
        value = 0;
        Span<byte> info = stackalloc byte[AnimationInfoSize];
        info.Clear();
        BinaryPrimitives.WriteInt32LittleEndian(info, AnimationInfoSize);
        if (!NativeMethods.GetHighContrastInfo(WindowsMetricMapping.SPI.GetAnimation, AnimationInfoSize, ref MemoryMarshal.GetReference(info), 0))
        {
            return false;
        }

        value = BinaryPrimitives.ReadInt32LittleEndian(info[sizeof(int)..]) != 0 ? 1 : 0;
        return true;
    }
}
