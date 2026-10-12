// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Completes software rasterization into a reusable fixed-size surface.</summary>
internal sealed class DashboardBenchmarkProbe : IDisposable
{
    /// <summary>Stores the raster width in device-independent units at 96 DPI.</summary>
    private const int Width = 1280;

    /// <summary>Stores the raster height in device-independent units at 96 DPI.</summary>
    private const int Height = 800;

#if RPF_PORTABLE_PROBE
    /// <summary>Owns the portable CPU image surface.</summary>
    private readonly global::SkiaSharp.SKSurface _surface = global::SkiaSharp.SKSurface.Create(new global::SkiaSharp.SKImageInfo(Width, Height));

    /// <summary>Renders the portable visual tree.</summary>
    private readonly global::RPF.Wpf.Skia.SkiaVisualRenderer _renderer = new();
#else
    /// <summary>Stores the baseline raster DPI.</summary>
    private const int Dpi = 96;

    /// <summary>Owns the Microsoft WPF CPU bitmap.</summary>
    private readonly global::System.Windows.Media.Imaging.RenderTargetBitmap _surface = new(Width, Height, Dpi, Dpi, global::System.Windows.Media.PixelFormats.Pbgra32);

    /// <summary>Normalizes native content coordinates before rasterization.</summary>
    private readonly global::System.Windows.Media.DrawingVisual _scene = new();

    /// <summary>Reuses the native visual brush across content scenes.</summary>
    private readonly global::System.Windows.Media.VisualBrush _brush = new()
    {
        ViewboxUnits = global::System.Windows.Media.BrushMappingMode.Absolute,
        ViewportUnits = global::System.Windows.Media.BrushMappingMode.Absolute,
        Viewbox = new(0, 0, Width, Height),
        Viewport = new(0, 0, Width, Height),
        Stretch = global::System.Windows.Media.Stretch.None,
    };

    /// <summary>Stops after pending binding priority callbacks complete.</summary>
    private static readonly global::System.Windows.Threading.DispatcherFrame BindingFrame = new(false);

    /// <summary>Reuses the dispatcher completion callback.</summary>
    private static readonly Action BindingCompleted = static () => BindingFrame.Continue = false;
#endif

    /// <summary>Initializes reusable raster state outside measured work.</summary>
    internal DashboardBenchmarkProbe()
    {
#if !RPF_PORTABLE_PROBE
        using var drawing = _scene.RenderOpen();
        drawing.DrawRectangle(_brush, null, new(0, 0, Width, Height));
#endif
    }

    /// <summary>Aligns the client viewport before measurement begins.</summary>
    /// <param name="window">The window containing fixed-size benchmark content.</param>
    internal static void PrepareViewport(global::System.Windows.Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
#if RPF_PORTABLE_PROBE
        window.Width = Width;
        window.Height = Height;
#else
        window.SizeToContent = global::System.Windows.SizeToContent.WidthAndHeight;
#endif
        window.UpdateLayout();
    }

    /// <summary>Completes queued binding callbacks before returning to the driver.</summary>
    /// <param name="window">The dashboard window owning the dispatcher.</param>
    internal static void FlushBindings(global::System.Windows.Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
#if RPF_PORTABLE_PROBE
        window.Dispatcher.Pump();
#else
        BindingFrame.Continue = true;
        _ = window.Dispatcher.BeginInvoke(global::System.Windows.Threading.DispatcherPriority.DataBind, BindingCompleted);
        global::System.Windows.Threading.Dispatcher.PushFrame(BindingFrame);
#endif
    }

    /// <summary>Registers the portable host before dashboard windows are shown.</summary>
    /// <param name="app">The dashboard application.</param>
    internal static void Initialize(App app)
    {
        ArgumentNullException.ThrowIfNull(app);
#if RPF_PORTABLE_PROBE
        global::RPFBootstrap.Initialize();
        global::RPF.Presentation.PresentationRuntime.ActivateApplication(app);
#endif
    }

    /// <summary>Rasterizes an already arranged dashboard visual synchronously.</summary>
    /// <param name="window">The arranged dashboard window.</param>
    internal void Render(global::System.Windows.FrameworkElement window)
    {
        ArgumentNullException.ThrowIfNull(window);
#if RPF_PORTABLE_PROBE
        _surface.Canvas.Clear(global::SkiaSharp.SKColors.Transparent);
        _renderer.Render(window, _surface.Canvas);
        _surface.Canvas.Flush();
#else
        _surface.Clear();
        _brush.Visual = window;
        _surface.Render(_scene);
#endif
    }

    /// <summary>Saves the completed software surface for visual comparison.</summary>
    /// <param name="path">The PNG output path.</param>
    internal void Save(string path)
    {
#if RPF_PORTABLE_PROBE
        using var image = _surface.Snapshot();
        using var encoded = image.Encode(global::SkiaSharp.SKEncodedImageFormat.Png, 100);
        using var output = global::System.IO.File.Create(path);
        encoded.SaveTo(output);
#else
        var encoder = new global::System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(global::System.Windows.Media.Imaging.BitmapFrame.Create(_surface));
        using var output = global::System.IO.File.Create(path);
        encoder.Save(output);
#endif
    }

    /// <summary>Releases the native raster surface when applicable.</summary>
    public void Dispose()
    {
#if RPF_PORTABLE_PROBE
        _surface.Dispose();
#endif
    }
}
