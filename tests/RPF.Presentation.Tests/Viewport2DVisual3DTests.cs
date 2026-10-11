// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how a Viewport2DVisual3D hosts a two-dimensional visual, paints it as a texture and forwards input to it.</summary>
[NotInParallel]
public sealed class Viewport2DVisual3DTests
{
    /// <summary>The extent of the viewport and the layout slot of the root in device independent pixels.</summary>
    private const double ViewportExtent = 200;

    /// <summary>The width of the hosted content.</summary>
    private const double ContentWidth = 40;

    /// <summary>The height of the hosted content.</summary>
    private const double ContentHeight = 20;

    /// <summary>The extent of the square hosted panel used for input tests.</summary>
    private const double PanelExtent = 100;

    /// <summary>The left quarter of the panel, in panel coordinates.</summary>
    private const double HalfPanel = 50;

    /// <summary>The camera distance from the surface.</summary>
    private const double CameraDistance = 2;

    /// <summary>The width of the orthographic view that exactly covers the surface.</summary>
    private const double CameraWidth = 2;

    /// <summary>The index of the last vertex of the first triangle.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The index of the last vertex of the quad.</summary>
    private const int FourthVertex = 3;

    /// <summary>The offset of the alpha channel in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of events that the viewport and the root observe.</summary>
    private const int RouteLength = 2;

    /// <summary>The number of renders after the hosted visual changed once.</summary>
    private const int RenderCount = 2;

    /// <summary>The number of handlers that a button press reaches.</summary>
    private const int ButtonRoute = 3;

    /// <summary>The number of layers of the grouped material.</summary>
    private const int GroupLayers = 2;

    /// <summary>The near plane distance of the camera.</summary>
    private const double NearPlane = 0.1;

    /// <summary>The far plane distance of the camera.</summary>
    private const double FarPlane = 10;

    /// <summary>The width of the colored borders at the sides of the transparent test panel.</summary>
    private const double Margin = 30;

    /// <summary>A horizontal viewport position over the left border of the transparent test panel.</summary>
    private const double EdgeX = 15;

    /// <summary>The hosted coordinate that a quarter of the viewport extent maps to.</summary>
    private const double HostedQuarter = 25;

    /// <summary>The number of digits that mapped coordinates are compared with.</summary>
    private const int Precision = 6;

    /// <summary>A quarter of the viewport extent.</summary>
    private const double QuarterExtent = 50;

    /// <summary>Half of the viewport extent.</summary>
    private const double MiddleExtent = 100;

    /// <summary>Three quarters of the viewport extent.</summary>
    private const double ThreeQuarterExtent = 150;

    /// <summary>The probe point over the left half of the surface.</summary>
    private static readonly Point LeftProbe = new(QuarterExtent, MiddleExtent);

    /// <summary>The probe point over the right half of the surface.</summary>
    private static readonly Point RightProbe = new(ThreeQuarterExtent, MiddleExtent);

    /// <summary>The probe point over the middle of the surface.</summary>
    private static readonly Point MiddleProbe = new(MiddleExtent, MiddleExtent);

    /// <summary>The routed event raised on hosted elements to observe the route.</summary>
    private static readonly RoutedEvent ProbeEvent = EventManager.RegisterRoutedEvent(
        "Probe",
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(Viewport2DVisual3DTests));

    /// <summary>The rasterizer that was registered before the test.</summary>
    private IVisualRasterizer? _previous;

    /// <summary>Installs a recording rasterizer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = ImageServices.VisualRasterizer;
        ImageServices.VisualRasterizer = new RecordingRasterizer();
    }

    /// <summary>Restores the rasterizer of the process.</summary>
    [After(Test)]
    public void AfterTest() => ImageServices.VisualRasterizer = _previous;

    /// <summary>The hosted visual is the only visual child of the surface and the surface is its parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedVisualIsTheVisualChildOfTheSurface()
    {
        var surface = new Viewport2DVisual3D();
        var hosted = new DrawingVisual();
        surface.Visual = hosted;

        await Assert.That(VisualTreeHelper.GetChildrenCount(surface)).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetChild(surface, 0)).IsSameReferenceAs(hosted);
        await Assert.That(VisualTreeHelper.GetParent(hosted)).IsSameReferenceAs(surface);
        await Assert.That(hosted.IsDescendantOf(surface)).IsTrue();

        surface.Visual = null;
        await Assert.That(VisualTreeHelper.GetChildrenCount(surface)).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetParent(hosted)).IsNull();
    }

    /// <summary>A visual that another surface already hosts cannot be hosted again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHostedVisualCannotHaveASecondParent()
    {
        var hosted = new DrawingVisual();
        var first = new Viewport2DVisual3D { Visual = hosted };
        var second = new Viewport2DVisual3D();

        await Assert.That(() => second.Visual = hosted).Throws<ArgumentException>();
        await Assert.That(VisualTreeHelper.GetParent(hosted)).IsSameReferenceAs(first);
    }

    /// <summary>A hosted framework element inherits the data context of the viewport that shows its surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementInheritsTheDataContextOfTheViewport()
    {
        var viewport = new Viewport3D { DataContext = "context" };
        var surface = new Viewport2DVisual3D();
        viewport.Children.Add(surface);
        var element = new Border();
        var before = element.DataContext;
        surface.Visual = element;
        var inherited = element.DataContext;
        surface.Visual = null;
        var released = element.DataContext;

        await Assert.That(before).IsNull();
        await Assert.That(inherited).IsEqualTo("context");
        await Assert.That(released).IsNull();
    }

    /// <summary>The hosted element is measured and arranged at its desired size without a layout parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementIsLaidOutAtItsDesiredSize()
    {
        var element = new Border { Width = ContentWidth, Height = ContentHeight };
        var surface = new Viewport2DVisual3D { Visual = element };

        await Assert.That(element.RenderSize).IsEqualTo(new(ContentWidth, ContentHeight));
        await Assert.That(surface.Visual).IsSameReferenceAs(element);
    }

    /// <summary>An event raised on a hosted element bubbles through the surface to the viewport control and above it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsBubbleFromTheHostedElementToTheViewport()
    {
        var (root, viewport, hosted) = CreateScene(new Border { Width = PanelExtent, Height = PanelExtent });
        var seen = new List<object>();
        viewport.AddHandler(ProbeEvent, new RoutedEventHandler((sender, _) => seen.Add(sender)));
        root.AddHandler(ProbeEvent, new RoutedEventHandler((sender, _) => seen.Add(sender)));
        hosted.RaiseEvent(new(ProbeEvent, hosted));

        await Assert.That(seen.Count).IsEqualTo(RouteLength);
        await Assert.That(seen[0]).IsSameReferenceAs(viewport);
        await Assert.That(seen[1]).IsSameReferenceAs(root);
    }

    /// <summary>The material marked as the visual host is prepared with an image of the hosted visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostMaterialIsPreparedWithAnImageOfTheVisual()
    {
        var (viewport, _) = CreateTexturedViewport();
        var snapshot = ViewportSource(viewport).Prepare(1, 1)!;
        var layer = snapshot.Materials.Span[0].Layers.Span[0];
        var texture = layer.Texture!;

        await Assert.That(texture.PixelWidth).IsEqualTo((int)ContentWidth);
        await Assert.That(texture.PixelHeight).IsEqualTo((int)ContentHeight);
        await Assert.That(layer.TextureId).IsEqualTo(texture.Id);
        await Assert.That(texture.Pixels.Span[0]).IsEqualTo(RecordingRasterizer.Fill);
        await Assert.That(texture.Pixels.Span[AlphaOffset]).IsEqualTo(byte.MaxValue);
    }

    /// <summary>The hosted visual is rendered again only after it or its content changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedVisualIsRenderedOnlyWhenItChanged()
    {
        var rasterizer = (RecordingRasterizer)ImageServices.VisualRasterizer!;
        var (viewport, hosted) = CreateTexturedViewport();
        var source = ViewportSource(viewport);
        var first = source.Prepare(1, 1)!;
        var afterFirst = rasterizer.Count;
        var second = source.Prepare(1, 1)!;
        var afterSecond = rasterizer.Count;
        hosted.Visual!.InvalidateVisual();
        var third = source.Prepare(1, 1)!;
        var afterThird = rasterizer.Count;

        await Assert.That(afterFirst).IsEqualTo(1);
        await Assert.That(afterSecond).IsEqualTo(1);
        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(afterThird).IsEqualTo(RenderCount);
        await Assert.That(third.Materials.Span[0].Revision).IsGreaterThan(first.Materials.Span[0].Revision);
        await Assert.That(third.Materials.Span[0].Layers.Span[0].Texture!.Revision).IsGreaterThan(first.Materials.Span[0].Layers.Span[0].Texture!.Revision);
    }

    /// <summary>The host material may sit in a group next to other materials, which keep their order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostMaterialInAGroupKeepsTheOtherLayers()
    {
        var host = new DiffuseMaterial(Brushes.White);
        Viewport2DVisual3D.SetIsVisualHostMaterial(host, true);
        var group = new MaterialGroup();
        group.Children.Add(new EmissiveMaterial(Brushes.Blue));
        group.Children.Add(host);
        var (viewport, _) = CreateTexturedViewport(group);
        var layers = ViewportSource(viewport).Prepare(1, 1)!.Materials.Span[0].Layers;

        await Assert.That(layers.Length).IsEqualTo(GroupLayers);
        await Assert.That(layers.Span[0].Texture).IsNull();
        await Assert.That(layers.Span[1].Texture).IsNotNull();
    }

    /// <summary>A material group or several materials cannot be the visual host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidHostMaterialsAreRejected()
    {
        var group = new MaterialGroup();
        Viewport2DVisual3D.SetIsVisualHostMaterial(group, true);
        var many = new MaterialGroup();
        foreach (var _ in new[] { 0, 1 })
        {
            var host = new DiffuseMaterial(Brushes.White);
            Viewport2DVisual3D.SetIsVisualHostMaterial(host, true);
            many.Children.Add(host);
        }

        var surface = new Viewport2DVisual3D();
        await Assert.That(() => surface.Material = group).Throws<ArgumentException>();
        await Assert.That(() => surface.Material = many).Throws<ArgumentException>();
    }

    /// <summary>A point hit test of the root reaches the hosted element under the mapped surface point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputHitTestReachesTheHostedElementUnderTheMappedPoint()
    {
        var panel = new Canvas { Width = PanelExtent, Height = PanelExtent };
        var left = new Border { Width = HalfPanel, Height = PanelExtent, Background = Brushes.Red };
        var right = new Border { Width = HalfPanel, Height = PanelExtent, Background = Brushes.Blue };
        Canvas.SetLeft(right, HalfPanel);
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(right);
        var (root, viewport, _) = CreateScene(panel);

        var leftHit = root.InputHitTest(LeftProbe);
        var rightHit = root.InputHitTest(RightProbe);

        await Assert.That(leftHit).IsSameReferenceAs(left);
        await Assert.That(rightHit).IsSameReferenceAs(right);
        await Assert.That(viewport.IsAncestorOf(left)).IsTrue();
    }

    /// <summary>Pointer motion over the surface makes the hosted element the one the mouse is directly over, with a position in its own coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerMotionOverTheSurfaceReachesTheHostedElement()
    {
        var (root, viewport, left, right) = CreateSplitScene();
        object? source = null;
        root.MouseMove += (_, e) => source = e.OriginalSource;

        root.DispatchPointerMoved(LeftProbe);
        var overLeft = (Mouse.DirectlyOver, left.IsMouseOver, right.IsMouseOver, viewport.IsMouseOver, root.IsMouseOver);
        var leftPosition = Mouse.GetPosition(left);
        var rootPosition = Mouse.GetPosition(root);
        root.DispatchPointerMoved(RightProbe);
        var overRight = (Mouse.DirectlyOver, left.IsMouseOver, right.IsMouseOver);
        var rightPosition = Mouse.GetPosition(right);

        await Assert.That(source).IsSameReferenceAs(right);
        await Assert.That(overLeft).IsEqualTo((left, true, false, true, true));
        await Assert.That(Rounded(leftPosition)).IsEqualTo(new(HostedQuarter, HalfPanel));
        await Assert.That(Rounded(rootPosition)).IsEqualTo(LeftProbe);
        await Assert.That(overRight).IsEqualTo((right, false, true));
        await Assert.That(Rounded(rightPosition)).IsEqualTo(new(HostedQuarter, HalfPanel));
    }

    /// <summary>A button press over the surface tunnels from the root through the viewport to the hosted element, which receives it and no other element does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonPressOverTheSurfaceReachesTheHostedElement()
    {
        var (root, viewport, left, right) = CreateSplitScene();
        var order = new List<string>();
        root.PreviewMouseLeftButtonDown += (_, _) => order.Add("root");
        viewport.PreviewMouseLeftButtonDown += (_, _) => order.Add("viewport");
        left.MouseLeftButtonDown += (_, _) => order.Add("left");
        right.MouseLeftButtonDown += (_, _) => order.Add("right");

        root.DispatchPointerPressed(LeftProbe);
        root.DispatchPointerReleased(LeftProbe);

        await Assert.That(order.Count).IsEqualTo(ButtonRoute);
        await Assert.That(order[0]).IsEqualTo("root");
        await Assert.That(order[1]).IsEqualTo("viewport");
        await Assert.That(order[ButtonRoute - 1]).IsEqualTo("left");
    }

    /// <summary>A hosted element takes keyboard focus, and the viewport control reports the focus within it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementTakesKeyboardFocus()
    {
        var (_, viewport, left, _) = CreateSplitScene();
        left.Focusable = true;
        var focused = left.Focus();
        var within = (left.IsKeyboardFocused, viewport.IsKeyboardFocusWithin, Keyboard.FocusedElement);
        Keyboard.ClearFocus();

        await Assert.That(focused).IsTrue();
        await Assert.That(within).IsEqualTo((true, true, left));
    }

    /// <summary>A hosted element that captured the mouse keeps its mapped position when the pointer leaves it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedHostedElementKeepsTheMappedPositionBeyondItsBounds()
    {
        var (root, _, left, _) = CreateSplitScene();
        _ = left.CaptureMouse();
        try
        {
            root.DispatchPointerMoved(RightProbe);
            await Assert.That(Rounded(Mouse.GetPosition(left))).IsEqualTo(new(HalfPanel + HostedQuarter, HalfPanel));
        }
        finally
        {
            left.ReleaseMouseCapture();
        }
    }

    /// <summary>The window position of a point of a hosted element and the point of the element at a window position are inverse to each other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformsCrossTheSurfaceInBothDirections()
    {
        var (root, viewport, left, right) = CreateSplitScene();
        var inside = new Point(HostedQuarter, HalfPanel);
        var toRoot = left.TransformToAncestor(root).Transform(inside);
        var fromRoot = root.TransformToDescendant(left).Transform(LeftProbe);
        var toRight = left.TransformToVisual(right).Transform(inside);
        var toViewport = left.TransformToAncestor(viewport).Transform(inside);
        var screen = left.PointToScreen(inside);
        var fromScreen = left.PointFromScreen(LeftProbe);

        await Assert.That(Rounded(toRoot)).IsEqualTo(LeftProbe);
        await Assert.That(Rounded(fromRoot)).IsEqualTo(inside);
        await Assert.That(Rounded(toRight)).IsEqualTo(new(inside.X - HalfPanel, inside.Y));
        await Assert.That(Rounded(toViewport)).IsEqualTo(LeftProbe);
        await Assert.That(Rounded(screen)).IsEqualTo(LeftProbe);
        await Assert.That(Rounded(fromScreen)).IsEqualTo(inside);
        await Assert.That(Rounded(left.TranslatePoint(inside, root))).IsEqualTo(LeftProbe);
    }

    /// <summary>The transform of a hosted element to the three-dimensional ancestor ends on the surface in the coordinates of the ancestor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformToAThreeDimensionalAncestorEndsOnTheSurface()
    {
        var panel = new Border { Width = PanelExtent, Height = PanelExtent, Background = Brushes.Red };
        var surface = CreateSurface(panel, DefaultMaterial());
        surface.Transform = new TranslateTransform3D(0, 0, 1);
        var container = new ModelVisual3D();
        container.Children.Add(surface);
        var transform = panel.TransformToAncestor(container);

        await Assert.That(Rounded(transform.Transform(new(0, 0)))).IsEqualTo(new(-1, 1, 1));
        await Assert.That(Rounded(transform.Transform(new(PanelExtent, PanelExtent)))).IsEqualTo(new(1, -1, 1));
    }

    /// <summary>A transparent area of the hosted content falls back to the viewport control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentAreaOfTheHostedContentHitsTheViewport()
    {
        var panel = new Canvas { Width = PanelExtent, Height = PanelExtent };
        var left = new Border { Width = Margin, Height = PanelExtent, Background = Brushes.Red };
        var right = new Border { Width = Margin, Height = PanelExtent, Background = Brushes.Blue };
        Canvas.SetLeft(right, PanelExtent - Margin);
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(right);
        var (root, viewport, _) = CreateScene(panel);

        var hit = root.InputHitTest(MiddleProbe);
        var edge = root.InputHitTest(new(EdgeX, MiddleExtent));

        await Assert.That(hit).IsSameReferenceAs(viewport);
        await Assert.That(edge).IsNotSameReferenceAs(viewport);
    }

    /// <summary>The surface and the hosted visual keep working when the mapping is asked of a detached surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedSurfaceHostsWithoutAViewport()
    {
        var element = new Border { Width = ContentWidth, Height = ContentHeight, Background = Brushes.Red };
        var surface = new Viewport2DVisual3D { Visual = element };

        await Assert.That(element.InputHitTest(new(1, 1))).IsSameReferenceAs(element);
        await Assert.That(VisualTreeHelper.GetParent(surface)).IsNull();
    }

    /// <summary>Creates a scene whose hosted panel shows a red element on its left half and a blue one on its right half.</summary>
    /// <returns>The root, the viewport control and the two hosted elements.</returns>
    private static (Border Root, Viewport3D Viewport, Border Left, Border Right) CreateSplitScene()
    {
        var panel = new Canvas { Width = PanelExtent, Height = PanelExtent };
        var left = new Border { Width = HalfPanel, Height = PanelExtent, Background = Brushes.Red };
        var right = new Border { Width = HalfPanel, Height = PanelExtent, Background = Brushes.Blue };
        Canvas.SetLeft(right, HalfPanel);
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(right);
        var (root, viewport, _) = CreateScene(panel);
        return (root, viewport, left, right);
    }

    /// <summary>Rounds a point so that mapped coordinates can be compared exactly.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The rounded point.</returns>
    private static Point Rounded(Point point) => new(Math.Round(point.X, Precision), Math.Round(point.Y, Precision));

    /// <summary>Rounds a point so that mapped coordinates can be compared exactly.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The rounded point.</returns>
    private static Point3D Rounded(Point3D point) => new(Math.Round(point.X, Precision), Math.Round(point.Y, Precision), Math.Round(point.Z, Precision));

    /// <summary>Creates a root, a viewport and a surface hosting a visual.</summary>
    /// <param name="content">The element to host.</param>
    /// <returns>The root, the viewport control and the hosted element.</returns>
    private static (Border Root, Viewport3D Viewport, FrameworkElement Hosted) CreateScene(FrameworkElement content)
    {
        var viewport = new Viewport3D { Camera = CreateCamera() };
        viewport.Children.Add(CreateLight());
        viewport.Children.Add(CreateSurface(content, DefaultMaterial()));
        var root = new Border { Child = viewport };
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        return (root, viewport, content);
    }

    /// <summary>Creates a viewport visual that shows a surface hosting a drawing visual.</summary>
    /// <param name="material">The material of the surface, or null for a plain host material.</param>
    /// <returns>The viewport visual and the surface.</returns>
    private static (Viewport3DVisual Viewport, Viewport2DVisual3D Surface) CreateTexturedViewport(Material? material = null)
    {
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, ContentWidth, ContentHeight));
        }

        var viewport = new Viewport3DVisual { Viewport = new(0, 0, ViewportExtent, ViewportExtent), Camera = CreateCamera() };
        var surface = CreateSurface(drawing, material ?? DefaultMaterial());
        viewport.Children.Add(surface);
        return (viewport, surface);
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
    private static DiffuseMaterial DefaultMaterial()
    {
        var material = new DiffuseMaterial(Brushes.White);
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
        return material;
    }

    /// <summary>Creates a surface in the shape of a square with texture coordinates that start at the top left.</summary>
    /// <param name="content">The visual to host.</param>
    /// <param name="material">The material of the surface.</param>
    /// <returns>The surface.</returns>
    private static Viewport2DVisual3D CreateSurface(Visual content, Material material)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TextureCoordinates = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)],
            TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, FourthVertex],
        };
        return new() { Geometry = mesh, Material = material, Visual = content };
    }

    /// <summary>Creates a camera that looks at the surface along its normal and sees exactly its extent.</summary>
    /// <returns>The camera.</returns>
    private static OrthographicCamera CreateCamera() => new()
    {
        Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0), Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
    };

    /// <summary>Creates an ambient light so that the diffuse material shows its full color.</summary>
    /// <returns>The light visual.</returns>
    private static ModelVisual3D CreateLight() => new() { Content = new AmbientLight(Colors.White) };

    /// <summary>A rasterizer that fills the target with one color and counts its calls.</summary>
    private sealed class RecordingRasterizer : IVisualRasterizer
    {
        /// <summary>The blue channel that every rendered pixel has.</summary>
        internal const byte Fill = 200;

        /// <summary>The bytes of one pixel.</summary>
        private const int BytesPerPixel = 4;

        /// <summary>Gets the number of renders.</summary>
        internal int Count { get; private set; }

        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
        {
            Count++;
            for (var offset = 0; offset < pixels.Length; offset += BytesPerPixel)
            {
                pixels[offset] = Fill;
                pixels[offset + AlphaOffset] = byte.MaxValue;
            }
        }
    }
}
