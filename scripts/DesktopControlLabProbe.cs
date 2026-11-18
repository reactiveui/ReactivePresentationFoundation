// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Compile with RPFAdvancedProbeSource to capture the same application with either SDK.
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace DesktopControlLab;

/// <summary>Captures desktop control examples after native presentation has settled.</summary>
internal static class DesktopControlLabProbe
{
    /// <summary>Stores the one-shot presentation timer.</summary>
    private static DispatcherTimer? _timer;

    /// <summary>Starts the capture runner when an output path is supplied.</summary>
    [ModuleInitializer]
    internal static void Initialize()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT")))
        {
            return;
        }

        _timer = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += CapturePresentedWindow;
        _timer.Start();
    }

    /// <summary>Writes an opaque PNG using the selected presentation backend.</summary>
    /// <param name="visual">The arranged root visual.</param>
    /// <param name="width">The surface width.</param>
    /// <param name="height">The surface height.</param>
    /// <param name="path">The output filename.</param>
    internal static void Capture(FrameworkElement visual, int width, int height, string path)
    {
        visual.UpdateLayout();
#if RPF_PORTABLE
        using var bitmap = new SkiaSharp.SKBitmap(width, height);
        using var canvas = new SkiaSharp.SKCanvas(bitmap);
        canvas.Clear(SkiaSharp.SKColors.White);
        canvas.Translate(-(float)visual.Bounds.X, -(float)visual.Bounds.Y);
        new RPF.Wpf.Skia.SkiaVisualRenderer().Render(visual, canvas);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, png.ToArray());
#else
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
#endif
    }

    /// <summary>Captures a complete lab session and closes its native window.</summary>
    /// <param name="sender">The capture timer.</param>
    /// <param name="args">The timer event.</param>
    private static void CapturePresentedWindow(object? sender, EventArgs args)
    {
        if (Application.Current.MainWindow is not MainWindow { IsLoaded: true } window)
        {
            return;
        }

        _timer?.Stop();
        var output = Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT")
            ?? throw new InvalidOperationException("The capture output path is missing.");
        try
        {
            window.CaptureProbeScenes(output);
        }
        catch (Exception error)
        {
            File.WriteAllText(output, "error=" + error);
        }
        finally
        {
            window.Close();
        }
    }
}

/// <summary>Supplies capture actions without adding diagnostic controls to the lab.</summary>
public partial class MainWindow
{
    /// <summary>Captures masks, resized panes and independent help/message content.</summary>
    /// <param name="output">The report path and image filename prefix.</param>
    internal void CaptureProbeScenes(string output)
    {
        const int MaskLength = 6;
        const double LeftWeight = 2;
        UpdateLayout();
        var root = (FrameworkElement)(Content ?? throw new InvalidOperationException("The lab content is missing."));
        var width = (int)Math.Ceiling(root.ActualWidth);
        var height = (int)Math.Ceiling(root.ActualHeight);
        var values = new List<string>();
        DesktopControlLabProbe.Capture(root, width, height, output + ".baseline.png");
        var password = FindPassword(root) ?? throw new InvalidOperationException("The masked input is missing.");
        values.Add("password-mask=" + ((int)password.PasswordChar).ToString(CultureInfo.InvariantCulture));
        values.Add("password-font=" + password.FontFamily.Source);
        values.Add("password-font-size=" + password.FontSize.ToString(CultureInfo.InvariantCulture));
        values.Add("password-length=" + MaskLength.ToString(CultureInfo.InvariantCulture));
        password.Password = new string('x', MaskLength);
        DesktopControlLabProbe.Capture(root, width, height, output + ".masked.png");
        password.PasswordChar = '*';
        DesktopControlLabProbe.Capture(root, width, height, output + ".alternate-mask.png");
        _panes.ColumnDefinitions[0].Width = new(LeftWeight, GridUnitType.Star);
        UpdateLayout();
        values.Add("left-pane-width=" + _panes.ColumnDefinitions[0].ActualWidth.ToString(CultureInfo.InvariantCulture));
        values.Add("grip-width=" + _panes.ColumnDefinitions[1].ActualWidth.ToString(CultureInfo.InvariantCulture));
        values.Add("right-pane-width=" + _panes.ColumnDefinitions[2].ActualWidth.ToString(CultureInfo.InvariantCulture));
        DesktopControlLabProbe.Capture(root, width, height, output + ".resized.png");
        _help.IsOpen = true;
        _help.UpdateLayout();
        DesktopControlLabProbe.Capture(_help, (int)Math.Ceiling(_help.ActualWidth), (int)Math.Ceiling(_help.ActualHeight), output + ".help.png");
        values.Add("help-open=" + _help.IsOpen);
        _help.IsOpen = false;
        _message.IsOpen = true;
        var message = (FrameworkElement)(_message.Child ?? throw new InvalidOperationException("The independent message is missing."));
        message.UpdateLayout();
        DesktopControlLabProbe.Capture(message, (int)Math.Ceiling(message.ActualWidth), (int)Math.Ceiling(message.ActualHeight), output + ".message.png");
        values.Add("message-open=" + _message.IsOpen);
        _message.IsOpen = false;
        File.WriteAllLines(output, values);
    }

    /// <summary>Finds masked input through the actual visual tree.</summary>
    /// <param name="root">The search root.</param>
    /// <returns>The first password control, if present.</returns>
    private static PasswordBox? FindPassword(DependencyObject root)
    {
        if (root is PasswordBox password)
        {
            return password;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (FindPassword(VisualTreeHelper.GetChild(root, index)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
