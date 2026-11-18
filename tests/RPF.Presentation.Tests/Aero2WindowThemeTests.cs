// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shell;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme styles of the window, its resize grip and the page from the Aero2 theme dictionary: the template trees, the values, the link to the grip and the drawing.</summary>
[NotInParallel]
public sealed class Aero2WindowThemeTests
{
    /// <summary>The width of the hosted window.</summary>
    private const double WindowWidth = 300;

    /// <summary>The height of the hosted window.</summary>
    private const double WindowHeight = 200;

    /// <summary>The width of the scroll bar that the grip takes as its minimum size.</summary>
    private const double GripMinimum = 17;

    /// <summary>The distance from the right and bottom edge of the window to a point on the grip.</summary>
    private const double InsideGrip = 3;

    /// <summary>The distance from the right and bottom edge of the window to a point beyond the grip.</summary>
    private const double BeyondGrip = 40;

    /// <summary>The margin of the stepped corner of the grip.</summary>
    private const double CornerMargin = 2;

    /// <summary>The size of the content of the page.</summary>
    private const double ContentSize = 10;

    /// <summary>The name of the resize grip of the template.</summary>
    private const string GripName = "WindowResizeGrip";

    /// <summary>The count of the children of the grip: the stepped corner.</summary>
    private const int GripChildren = 1;

    /// <summary>The count of the children of the template root of a window with a grip.</summary>
    private const int GripRootChildren = 2;

    /// <summary>A window without a grip has a border around an adorner decorator that holds the content presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateOfAWindowIsABorderAroundTheContent()
    {
        var window = Host(new() { Content = new Border() });
        await Assert.That(DependencyPropertyHelper.GetValueSource(window, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(window, 0);
        await Assert.That(border.Background).IsSameReferenceAs(window.Background);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(window.BorderBrush);
        var decorator = (AdornerDecorator)border.Child;
        var presenter = (ContentPresenter)decorator.Child;
        await Assert.That(presenter.Content).IsSameReferenceAs(window.Content);
        await Assert.That(window.Template!.FindName(GripName, window)).IsNull();
        await Assert.That(WindowChromeHitTester.HitTest(window, GripPoint(window), out _)).IsEqualTo(WindowChromeRegion.Client);
    }

    /// <summary>The style gives a window the colors of the system.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheSystemColors()
    {
        var window = Host(new());
        await Assert.That(window.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(window.Background).IsSameReferenceAs(SystemColors.WindowBrush);
    }

    /// <summary>A window draws only what its template draws: the background in a border, not in the window itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WindowRendersTheBorderOfItsTemplate()
    {
        var window = Host(new());
        using var own = new DrawingRecorder();
        window.RenderDrawing(own);
        var border = (Border)VisualTreeHelper.GetChild(window, 0);
        var drawn = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(drawn.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.WindowBrush));
    }

    /// <summary>The resize mode CanResizeWithGrip gives the window the template with the grip, and the grip links to its window.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripTemplateHasTheGripThatLinksToItsWindow()
    {
        var window = Host(new() { ResizeMode = ResizeMode.CanResizeWithGrip, Content = new Border() });
        var border = (Border)VisualTreeHelper.GetChild(window, 0);
        var grid = (Grid)border.Child;
        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(GripRootChildren);
        await Assert.That(grid.Children[0]).IsTypeOf<AdornerDecorator>();
        var grip = (ResizeGrip)window.Template!.FindName(GripName, window)!;
        await Assert.That(grid.Children[1]).IsSameReferenceAs(grip);
        await Assert.That(grip.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(grip.VerticalAlignment).IsEqualTo(VerticalAlignment.Bottom);
        await Assert.That(grip.IsTabStop).IsFalse();
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(WindowChromeHitTester.HitTest(window, GripPoint(window), out _)).IsEqualTo(WindowChromeRegion.ResizeBorder);
    }

    /// <summary>The grip shows only while the window is in the normal state, and a window that takes another resize mode loses it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripShowsOnlyWhileTheWindowIsNormal()
    {
        var window = Host(new() { ResizeMode = ResizeMode.CanResizeWithGrip });
        var grip = (ResizeGrip)window.Template!.FindName(GripName, window)!;
        window.WindowState = WindowState.Maximized;
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Collapsed);
        window.WindowState = WindowState.Normal;
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Visible);
        window.ResizeMode = ResizeMode.CanResize;
        _ = window.ApplyTemplate();
        await Assert.That(window.Template!.FindName(GripName, window)).IsNull();
        await Assert.That(WindowChromeHitTester.HitTest(window, GripPoint(window), out _)).IsEqualTo(WindowChromeRegion.Client);
    }

    /// <summary>A point on the grip resizes the window from its bottom corner, as WM_NCHITTEST does in WPF; other points do not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PointOnTheGripStartsAResizeFromTheBottomCorner()
    {
        var window = Host(new() { ResizeMode = ResizeMode.CanResizeWithGrip });
        var off = new Point(window.RenderSize.Width - BeyondGrip, window.RenderSize.Height - BeyondGrip);
        var onGrip = WindowChromeHitTester.HitTest(window, GripPoint(window), out var direction);
        await Assert.That(onGrip).IsEqualTo(WindowChromeRegion.ResizeBorder);
        await Assert.That(direction).IsEqualTo(ResizeGripDirection.BottomRight);
        var elsewhere = WindowChromeHitTester.HitTest(window, off, out var none);
        await Assert.That(elsewhere).IsEqualTo(WindowChromeRegion.Client);
        await Assert.That(none).IsEqualTo(ResizeGripDirection.None);
        window.FlowDirection = FlowDirection.RightToLeft;
        window.UpdateLayout();
        var grip = (ResizeGrip)window.Template!.FindName(GripName, window)!;
        _ = WindowChromeHitTester.HitTest(window, grip.TranslatePoint(new(InsideGrip, InsideGrip), window), out var mirrored);
        await Assert.That(mirrored).IsEqualTo(ResizeGripDirection.BottomLeft);
    }

    /// <summary>The grip does not resize a window that cannot be resized with it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripIsIgnoredWithoutTheGripResizeMode()
    {
        var window = Host(new() { ResizeMode = ResizeMode.CanResizeWithGrip });
        window.ResizeMode = ResizeMode.NoResize;
        await Assert.That(WindowChromeHitTester.HitTest(window, GripPoint(window), out _)).IsEqualTo(WindowChromeRegion.Client);
    }

    /// <summary>The style of the grip gives it the size of a scroll bar, a transparent background and a grid around the stepped corner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ResizeGripHasTheThemeTemplateAndValues()
    {
        var grip = Aero2ButtonThemeTests.Host(new ResizeGrip());
        await Assert.That(grip.MinWidth).IsEqualTo(SystemParameters.VerticalScrollBarWidth);
        await Assert.That(grip.MinHeight).IsEqualTo(SystemParameters.HorizontalScrollBarHeight);
        await Assert.That(grip.MinWidth).IsEqualTo(GripMinimum);
        await Assert.That(grip.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(VisualTreeHelper.GetChildrenCount(grip)).IsEqualTo(1);
        var grid = (Grid)VisualTreeHelper.GetChild(grip, 0);
        await Assert.That(grid.SnapsToDevicePixels).IsTrue();
        await Assert.That(grid.Background).IsSameReferenceAs(grip.Background);
        await Assert.That(grid.Children.Count).IsEqualTo(GripChildren);
        var corner = (ShapePath)grid.Children[0];
        await Assert.That(corner.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(corner.VerticalAlignment).IsEqualTo(VerticalAlignment.Bottom);
        Thickness expected = new(0, 0, CornerMargin, CornerMargin);
        await Assert.That(corner.Margin).IsEqualTo(expected);
        await Assert.That(corner.Fill).IsTypeOf<DrawingBrush>();
        await Assert.That(((DrawingBrush)corner.Fill!).TileMode).IsEqualTo(TileMode.Tile);
    }

    /// <summary>A page has a border around the content, from the theme template, that takes the background of the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageHasTheThemeTemplate()
    {
        var content = new Border { Width = ContentSize, Height = ContentSize };
        var page = new Page { Content = content, Background = Brushes.Red };
        var host = new StackPanel();
        _ = host.Children.Add(page);
        host.Measure(new(WindowWidth, WindowHeight));
        host.Arrange(new(0, 0, WindowWidth, WindowHeight));
        var presenter = (Control)VisualTreeHelper.GetChild(page, 0);
        _ = presenter.ApplyTemplate();
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(1);
        var border = (Border)VisualTreeHelper.GetChild(presenter, 0);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(((ContentPresenter)border.Child).Content).IsSameReferenceAs(content);
        await Assert.That(page.DesiredSize).IsEqualTo(new(ContentSize, ContentSize));
        page.Background = Brushes.Blue;
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>A page draws only what its template draws.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageDrawsNothingItself()
    {
        var page = new Page { Background = Brushes.Red };
        page.Measure(new(WindowWidth, WindowHeight));
        page.Arrange(new(0, 0, WindowWidth, WindowHeight));
        using var own = new DrawingRecorder();
        page.RenderDrawing(own);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Finds the point of a window that is on its grip.</summary>
    /// <param name="window">The laid out window.</param>
    /// <returns>The point.</returns>
    private static Point GripPoint(Window window) => new(window.RenderSize.Width - InsideGrip, window.RenderSize.Height - InsideGrip);

    /// <summary>Applies the template of a window that has no native host and lays it out in a fixed size.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The same window after layout.</returns>
    private static Window Host(Window window)
    {
        // A window takes its theme style when it is initialized, which showing it does.
        window.Visibility = Visibility.Visible;
        window.BeginInit();
        window.EndInit();
        _ = window.ApplyTemplate();
        window.SetClientSize(new(WindowWidth, WindowHeight));
        return window;
    }
}
#endif
