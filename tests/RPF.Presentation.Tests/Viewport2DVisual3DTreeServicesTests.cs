// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the tree services of an element on a Viewport2DVisual3D: enabled state, presentation source, loaded state, visibility, keyboard navigation and caching.</summary>
[NotInParallel]
public sealed class Viewport2DVisual3DTreeServicesTests
{
    /// <summary>The extent of the viewport and the layout slot of the root in device independent pixels.</summary>
    private const double ViewportExtent = 200;

    /// <summary>The width of one hosted element.</summary>
    private const double ElementWidth = 50;

    /// <summary>The height of one hosted element.</summary>
    private const double ElementHeight = 100;

    /// <summary>The camera distance from the surface.</summary>
    private const double CameraDistance = 2;

    /// <summary>The width of the orthographic view that exactly covers the surface.</summary>
    private const double CameraWidth = 2;

    /// <summary>The near plane distance of the camera.</summary>
    private const double NearPlane = 0.1;

    /// <summary>The far plane distance of the camera.</summary>
    private const double FarPlane = 10;

    /// <summary>The index of the third vertex of a quad triangle.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The index of the fourth vertex of a quad.</summary>
    private const int FourthVertex = 3;

    /// <summary>A minimum cache invalidation threshold that differs from the default.</summary>
    private const double MinimumThreshold = 0.5;

    /// <summary>A maximum cache invalidation threshold that differs from the default.</summary>
    private const double MaximumThreshold = 2;

    /// <summary>The rasterizer that was registered before the test.</summary>
    private IVisualRasterizer? _previousRasterizer;

    /// <summary>The host factory that was registered before the test.</summary>
    private IPresentationHostFactory? _previousFactory;

    /// <summary>Installs a rasterizer and a window host that does nothing.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousRasterizer = ImageServices.VisualRasterizer;
        ImageServices.VisualRasterizer = new FillRasterizer();
        _previousFactory = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new FakeHostFactory();
    }

    /// <summary>Restores the rasterizer and the host factory of the process.</summary>
    [After(Test)]
    public void AfterTest()
    {
        ImageServices.VisualRasterizer = _previousRasterizer;
        PresentationRuntime.HostFactory = _previousFactory!;
    }

    /// <summary>A hosted element is disabled while the viewport control is, and follows it when it is enabled again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementFollowsTheEnabledStateOfTheViewport()
    {
        var (_, viewport, left, _) = CreateScene();
        viewport.IsEnabled = false;
        var disabled = left.IsEnabled;
        viewport.IsEnabled = true;
        var enabled = left.IsEnabled;

        await Assert.That(disabled).IsFalse();
        await Assert.That(enabled).IsTrue();
    }

    /// <summary>A hosted element that is disabled itself stays disabled when the viewport control is enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocallyDisabledHostedElementStaysDisabled()
    {
        var (_, viewport, left, right) = CreateScene();
        left.IsEnabled = false;
        viewport.IsEnabled = false;
        viewport.IsEnabled = true;

        await Assert.That(left.IsEnabled).IsFalse();
        await Assert.That(right.IsEnabled).IsTrue();
    }

    /// <summary>A hosted element is disabled when an ancestor of the viewport control is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementFollowsTheEnabledStateOfAnAncestorOfTheViewport()
    {
        var (root, _, left, _) = CreateScene();
        root.IsEnabled = false;
        var disabled = left.IsEnabled;
        root.IsEnabled = true;

        await Assert.That(disabled).IsFalse();
        await Assert.That(left.IsEnabled).IsTrue();
    }

    /// <summary>An element that is hosted in a disabled viewport is disabled, and it is enabled again when the surface lets it go.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementHostedLaterTakesTheEnabledStateOfTheViewport()
    {
        var (_, viewport, _, _) = CreateScene();
        viewport.IsEnabled = false;
        var late = new Border { Width = ElementWidth, Height = ElementHeight };
        var surface = CreateSurface(late);
        viewport.Children.Add(surface);
        var disabled = late.IsEnabled;
        surface.Visual = null;

        await Assert.That(disabled).IsFalse();
        await Assert.That(late.IsEnabled).IsTrue();
    }

    /// <summary>A hosted element is presented by the source of the window, and by none before the window is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementIsPresentedByTheSourceOfTheWindow()
    {
        var (window, _, left, _) = CreateWindowScene();
        var before = PresentationSource.FromVisual(left);
        try
        {
            window.Show();
            var source = PresentationSource.FromVisual(left);

            await Assert.That(before).IsNull();
            await Assert.That(source).IsNotNull();
            await Assert.That(source).IsSameReferenceAs(PresentationSource.FromVisual(window));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A handler of the source changed event of a hosted element is called when the window takes the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceChangedReachesTheHostedElement()
    {
        var (window, _, left, _) = CreateWindowScene();
        var changes = 0;
        PresentationSource.AddSourceChangedHandler(left, (_, _) => changes++);
        try
        {
            window.Show();

            await Assert.That(changes).IsEqualTo(1);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A hosted element is loaded with its window and unloaded when the window closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementIsLoadedAndUnloadedWithTheWindow()
    {
        var (window, _, left, _) = CreateWindowScene();
        var loaded = 0;
        var unloaded = 0;
        left.Loaded += (_, _) => loaded++;
        left.Unloaded += (_, _) => unloaded++;
        var before = left.IsLoaded;
        window.Show();
        var shown = (left.IsLoaded, loaded);
        window.Close();
        window.Dispatcher.Pump();

        await Assert.That(before).IsFalse();
        await Assert.That(shown).IsEqualTo((true, 1));
        await Assert.That(left.IsLoaded).IsFalse();
        await Assert.That(unloaded).IsEqualTo(1);
    }

    /// <summary>An element whose surface joins the viewport of a shown window is loaded, and unloaded when the surface leaves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementOfASurfaceThatJoinsAShownViewportIsLoaded()
    {
        var viewport = new Viewport3D { Camera = CreateCamera() };
        var window = new Window { Content = viewport, Width = ViewportExtent, Height = ViewportExtent };
        var late = new Border { Width = ElementWidth, Height = ElementHeight };
        var surface = CreateSurface(late);
        try
        {
            window.Show();
            viewport.Children.Add(surface);
            window.Dispatcher.Pump();
            var joined = late.IsLoaded;
            _ = viewport.Children.Remove(surface);
            window.Dispatcher.Pump();

            await Assert.That(joined).IsTrue();
            await Assert.That(late.IsLoaded).IsFalse();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A hosted element is visible in a shown window and not visible when the viewport control is collapsed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementIsVisibleWhileTheViewportIsShown()
    {
        var (window, viewport, left, _) = CreateWindowScene();
        try
        {
            window.Show();
            var shown = left.IsVisible;
            viewport.Visibility = Visibility.Collapsed;
            var collapsed = left.IsVisible;

            await Assert.That(shown).IsTrue();
            await Assert.That(collapsed).IsFalse();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Tab and Shift+Tab move focus between the hosted elements and the elements around the viewport.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabMovesFocusThroughTheHostedElements()
    {
        var (window, _, left, right) = CreateWindowScene(focusable: true);
        try
        {
            window.Show();
            var stops = new List<IInputElement?>();
            _ = left.Focus();
            _ = left.MoveFocus(new(FocusNavigationDirection.Next));
            stops.Add(Keyboard.FocusedElement);
            _ = right.MoveFocus(new(FocusNavigationDirection.Previous));
            stops.Add(Keyboard.FocusedElement);

            await Assert.That(stops[0]).IsSameReferenceAs(right);
            await Assert.That(stops[1]).IsSameReferenceAs(left);
        }
        finally
        {
            Keyboard.ClearFocus();
            window.Close();
        }
    }

    /// <summary>Tab leaves the hosted tree for the next element of the window and enters it again from the element before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabLeavesAndEntersTheHostedTree()
    {
        var before = new Border { Width = ElementWidth, Height = ElementHeight, Focusable = true };
        var after = new Border { Width = ElementWidth, Height = ElementHeight, Focusable = true };
        var viewport = new Viewport3D { Camera = CreateCamera() };
        var left = new Border { Width = ElementWidth, Height = ElementHeight, Focusable = true };
        viewport.Children.Add(CreateSurface(left));
        var panel = new StackPanel();
        _ = panel.Children.Add(before);
        _ = panel.Children.Add(viewport);
        _ = panel.Children.Add(after);
        var window = new Window { Content = panel, Width = ViewportExtent, Height = ViewportExtent };
        try
        {
            window.Show();
            _ = before.Focus();
            _ = before.MoveFocus(new(FocusNavigationDirection.Next));
            var entered = Keyboard.FocusedElement;
            _ = left.MoveFocus(new(FocusNavigationDirection.Next));
            var leaving = Keyboard.FocusedElement;
            _ = after.MoveFocus(new(FocusNavigationDirection.Previous));
            var back = Keyboard.FocusedElement;

            await Assert.That(entered).IsSameReferenceAs(left);
            await Assert.That(leaving).IsSameReferenceAs(after);
            await Assert.That(back).IsSameReferenceAs(left);
        }
        finally
        {
            Keyboard.ClearFocus();
            window.Close();
        }
    }

    /// <summary>The caching hint and thresholds of the surface reach the brush of the host material.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachingOptionsOfTheSurfaceReachTheHostBrush()
    {
        var surface = CreateSurface(new Border { Width = ElementWidth, Height = ElementHeight });
        var initial = HostBrush(surface) as VisualBrush;
        RenderOptions.SetCachingHint(surface, CachingHint.Cache);
        RenderOptions.SetCacheInvalidationThresholdMinimum(surface, MinimumThreshold);
        RenderOptions.SetCacheInvalidationThresholdMaximum(surface, MaximumThreshold);
        var brush = HostBrush(surface) as VisualBrush;

        await Assert.That(initial).IsNotNull();
        await Assert.That(brush).IsSameReferenceAs(initial);
        await Assert.That(RenderOptions.GetCachingHint(brush!)).IsEqualTo(CachingHint.Cache);
        await Assert.That(RenderOptions.GetCacheInvalidationThresholdMinimum(brush!)).IsEqualTo(MinimumThreshold);
        await Assert.That(RenderOptions.GetCacheInvalidationThresholdMaximum(brush!)).IsEqualTo(MaximumThreshold);
        await Assert.That(brush!.Visual).IsSameReferenceAs(surface.Visual);
    }

    /// <summary>The host brush carries the caching options that were set before the material was generated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachingOptionsSetBeforeTheMaterialAreKept()
    {
        var surface = new Viewport2DVisual3D();
        RenderOptions.SetCachingHint(surface, CachingHint.Cache);
        surface.Visual = new Border { Width = ElementWidth, Height = ElementHeight };
        surface.Material = CreateHostMaterial();

        await Assert.That(RenderOptions.GetCachingHint((VisualBrush)HostBrush(surface)!)).IsEqualTo(CachingHint.Cache);
    }

    /// <summary>A bitmap cache on the surface makes the host material paint with a bitmap cache brush, and removing it restores the visual brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapCacheSwapsTheHostBrush()
    {
        var surface = CreateSurface(new Border { Width = ElementWidth, Height = ElementHeight });
        var cache = new BitmapCache();
        surface.CacheMode = cache;
        var cached = HostBrush(surface) as BitmapCacheBrush;
        var cachedCache = cached?.BitmapCache;
        var cachedTarget = cached?.Target;
        surface.CacheMode = null;
        var plain = HostBrush(surface);

        await Assert.That(cached).IsNotNull();
        await Assert.That(cachedCache).IsSameReferenceAs(cache);
        await Assert.That(cachedTarget).IsSameReferenceAs(surface.Visual);
        await Assert.That(plain).IsTypeOf<VisualBrush>();
    }

    /// <summary>A change of a property of the material of the surface prepares the host material again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedMaterialPropertyRegeneratesTheHostMaterial()
    {
        var material = CreateHostMaterial();
        var viewport = new Viewport3DVisual { Viewport = new(0, 0, ViewportExtent, ViewportExtent), Camera = CreateCamera() };
        viewport.Children.Add(CreateSurface(new Border { Width = ElementWidth, Height = ElementHeight, Background = Brushes.Red }, material));
        var source = ViewportSource(viewport);
        var first = source.Prepare(1, 1)!.Materials.Span[0].Layers.Span[0].Ambient;
        material.AmbientColor = Colors.Red;
        var second = source.Prepare(1, 1)!.Materials.Span[0].Layers.Span[0].Ambient;

        await Assert.That(second).IsNotEqualTo(first);
    }

    /// <summary>Reads the brush of the host material copy of a surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The brush of the generated material.</returns>
    private static Brush? HostBrush(Viewport2DVisual3D surface)
    {
        var field = typeof(Viewport2DVisual3D).GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var model = (GeometryModel3D)field.GetValue(surface)!;
        return (model.Material as DiffuseMaterial)?.Brush;
    }

    /// <summary>Reads the scene source that a viewport visual draws with.</summary>
    /// <param name="viewport">The viewport visual.</param>
    /// <returns>The source.</returns>
    private static ViewportSceneSource ViewportSource(Viewport3DVisual viewport)
    {
        using var recorder = new DrawingRecorder();
        viewport.RenderDrawing(recorder);
        return ((ViewportDrawCommand)recorder.Commands[0]).Source;
    }

    /// <summary>Creates the host material, a white diffuse material marked as the visual host.</summary>
    /// <returns>The material.</returns>
    private static DiffuseMaterial CreateHostMaterial()
    {
        var material = new DiffuseMaterial(Brushes.White);
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
        return material;
    }

    /// <summary>Creates a surface in the shape of a square with texture coordinates that start at the top left.</summary>
    /// <param name="content">The visual to host.</param>
    /// <param name="material">The material of the surface, or null for a plain host material.</param>
    /// <returns>The surface.</returns>
    private static Viewport2DVisual3D CreateSurface(Visual content, Material? material = null)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TextureCoordinates = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)],
            TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, FourthVertex],
        };
        return new() { Geometry = mesh, Material = material ?? CreateHostMaterial(), Visual = content };
    }

    /// <summary>Creates a camera that looks at the surface along its normal and sees exactly its extent.</summary>
    /// <returns>The camera.</returns>
    private static OrthographicCamera CreateCamera() => new()
    {
        Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0), Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
    };

    /// <summary>Creates a root with a viewport that shows a surface hosting a panel of two elements side by side.</summary>
    /// <param name="focusable">Whether the hosted elements take keyboard focus.</param>
    /// <returns>The viewport control, the root of the hosted tree and its two elements, under a root that is laid out.</returns>
    private static (Border Root, Viewport3D Viewport, Border Left, Border Right) CreateScene(bool focusable = false)
    {
        var (viewport, left, right) = CreateViewport(focusable);
        var root = new Border { Child = viewport };
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        return (root, viewport, left, right);
    }

    /// <summary>Creates a window that shows a viewport with a surface hosting a panel of two elements side by side.</summary>
    /// <param name="focusable">Whether the hosted elements take keyboard focus.</param>
    /// <returns>The window, the viewport control and the two hosted elements.</returns>
    private static (Window Window, Viewport3D Viewport, Border Left, Border Right) CreateWindowScene(bool focusable = false)
    {
        var (viewport, left, right) = CreateViewport(focusable);
        return (new() { Content = viewport, Width = ViewportExtent, Height = ViewportExtent }, viewport, left, right);
    }

    /// <summary>Creates a viewport that shows a surface hosting a panel of two elements side by side.</summary>
    /// <param name="focusable">Whether the hosted elements take keyboard focus.</param>
    /// <returns>The viewport control and the two hosted elements.</returns>
    private static (Viewport3D Viewport, Border Left, Border Right) CreateViewport(bool focusable)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        var left = new Border { Width = ElementWidth, Height = ElementHeight, Focusable = focusable };
        var right = new Border { Width = ElementWidth, Height = ElementHeight, Focusable = focusable };
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(right);
        var viewport = new Viewport3D { Camera = CreateCamera() };
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        viewport.Children.Add(CreateSurface(panel));
        return (viewport, left, right);
    }

    /// <summary>A rasterizer that fills the target with one color.</summary>
    private sealed class FillRasterizer : IVisualRasterizer
    {
        /// <summary>The bytes of one pixel.</summary>
        private const int BytesPerPixel = 4;

        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY) =>
        Array.Fill(pixels, byte.MaxValue, 0, pixels.Length - (pixels.Length % BytesPerPixel));
    }

    /// <summary>Provides a native host that does nothing, so windows can show without a platform.</summary>
    private sealed class FakeHostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new FakeHost();
    }

    /// <summary>Tracks whether the fake window host is open.</summary>
    private sealed class FakeHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show()
        {
        }

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}
