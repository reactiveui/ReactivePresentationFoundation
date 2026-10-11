// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="ProgressBar"/> from the Aero2 theme dictionary and the template parts the control uses: the tree, the values, the states and the drawing.</summary>
[NotInParallel]
public sealed class Aero2ProgressBarThemeTests
{
    /// <summary>The default upper bound of a progress bar.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>The width of the hosted bar.</summary>
    private const double BarWidth = 200;

    /// <summary>The height of the hosted bar.</summary>
    private const double BarHeight = 20;

    /// <summary>The value of the bar in the tests that show a fraction.</summary>
    private const double HalfValue = 50;

    /// <summary>The width of the indicator at half the value.</summary>
    private const double HalfWidth = 100;

    /// <summary>The value of the bar in the tests that move it.</summary>
    private const double QuarterValue = 25;

    /// <summary>The width of the indicator at a quarter of the value.</summary>
    private const double QuarterWidth = 50;

    /// <summary>The upper bound the tests give the bar.</summary>
    private const double CustomMaximum = 10;

    /// <summary>The value the tests give a bar with a custom maximum.</summary>
    private const double CustomValue = 5;

    /// <summary>The width of the glow of a custom template.</summary>
    private const double GlowWidth = 30;

    /// <summary>The scale of the moving rectangle while the bar is indeterminate.</summary>
    private const double IndeterminateScale = 0.25;

    /// <summary>The scale of a rectangle that is not animated.</summary>
    private const double DefaultScale = 1;

    /// <summary>The milliseconds a scenario lets pass before it reads an animated value.</summary>
    private const int TickMilliseconds = 100;

    /// <summary>The count of the children of the template root.</summary>
    private const int ExpectedParts = 3;

    /// <summary>The count of the transforms of the moving rectangle.</summary>
    private const int TransformCount = 4;

    /// <summary>The count of the states of the template.</summary>
    private const int StateCount = 2;

    /// <summary>The count of the stops of the glow gradient.</summary>
    private const int GlowStops = 4;

    /// <summary>The index of the track among the children of the template root, and of the second transform.</summary>
    private const int SecondIndex = 1;

    /// <summary>The index of the indicator grid among the children of the template root.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The index of the fourth transform.</summary>
    private const int FourthIndex = 3;

    /// <summary>The angle of the template of a vertical bar.</summary>
    private const double VerticalAngle = -90;

    /// <summary>The value that is no orientation.</summary>
    private const int NoOrientation = 5;

    /// <summary>The center of the moving rectangle.</summary>
    private const double Center = 0.5;

    /// <summary>The name of the root of the template.</summary>
    private const string RootName = "TemplateRoot";

    /// <summary>The name of the indicator grid.</summary>
    private const string IndicatorGridName = "PART_Indicator";

    /// <summary>The name of the rectangle of the completed fraction.</summary>
    private const string IndicatorName = "Indicator";

    /// <summary>The name of the moving rectangle.</summary>
    private const string AnimationName = "Animation";

    /// <summary>The name of the element the state tests animate.</summary>
    private const string TargetName = "target";

    /// <summary>The origin of the moving rectangle.</summary>
    private static readonly Point CenterPoint = new(Center, Center);

    /// <summary>The border thickness of the bar.</summary>
    private static readonly Thickness UnitBorder = new(1);

    /// <summary>The template of a bar is a grid of the outline, the track and the indicator with the moving rectangle, in order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateIsAGridOfTheOutlineTheTrackAndTheIndicator()
    {
        var bar = Aero2ButtonThemeTests.Host(new ProgressBar());
        await Assert.That(DependencyPropertyHelper.GetValueSource(bar, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(bar)).IsEqualTo(1);
        var root = (Grid)VisualTreeHelper.GetChild(bar, 0);
        await Assert.That(root.Name).IsEqualTo(RootName);
        await Assert.That(VisualTreeHelper.GetChildrenCount(root)).IsEqualTo(ExpectedParts);
        var outline = (Border)VisualTreeHelper.GetChild(root, 0);
        var track = (Rectangle)VisualTreeHelper.GetChild(root, SecondIndex);
        var indicatorGrid = (Grid)VisualTreeHelper.GetChild(root, ThirdIndex);
        await Assert.That(track.Name).IsEqualTo("PART_Track");
        await Assert.That(indicatorGrid.Name).IsEqualTo(IndicatorGridName);
        await Assert.That(indicatorGrid.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(indicatorGrid.ClipToBounds).IsTrue();
        await Assert.That(outline.Background).IsSameReferenceAs(bar.Background);
        await Assert.That(outline.BorderBrush).IsSameReferenceAs(bar.BorderBrush);
        await Assert.That(outline.BorderThickness).IsEqualTo(UnitBorder);
        var indicator = (Rectangle)VisualTreeHelper.GetChild(indicatorGrid, 0);
        var animation = (Rectangle)VisualTreeHelper.GetChild(indicatorGrid, SecondIndex);
        await Assert.That(indicator.Name).IsEqualTo(IndicatorName);
        await Assert.That(animation.Name).IsEqualTo(AnimationName);
        await Assert.That(indicator.Fill).IsSameReferenceAs(bar.Foreground);
        await Assert.That(animation.Fill).IsSameReferenceAs(bar.Foreground);
        await Assert.That(animation.RenderTransformOrigin).IsEqualTo(CenterPoint);
        var transforms = (TransformGroup)animation.RenderTransform;
        await Assert.That(transforms.Children.Count).IsEqualTo(TransformCount);
        await Assert.That(transforms.Children[0]).IsTypeOf<ScaleTransform>();
        await Assert.That(transforms.Children[SecondIndex]).IsTypeOf<SkewTransform>();
        await Assert.That(transforms.Children[ThirdIndex]).IsTypeOf<RotateTransform>();
        await Assert.That(transforms.Children[FourthIndex]).IsTypeOf<TranslateTransform>();
    }

    /// <summary>The style gives the bar its green foreground, light background, gray border and its own defaults.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var bar = Aero2ButtonThemeTests.Host(new ProgressBar());
        await Assert.That(Aero2ButtonThemeTests.ColorOf(bar.Foreground)).IsEqualTo("#FF06B025");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(bar.Background)).IsEqualTo("#FFE6E6E6");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(bar.BorderBrush)).IsEqualTo("#FFBCBCBC");
        await Assert.That(bar.BorderThickness).IsEqualTo(UnitBorder);
        await Assert.That(bar.Maximum).IsEqualTo(DefaultMaximum);
        await Assert.That(bar.Focusable).IsFalse();
        await Assert.That(bar.IsIndeterminate).IsFalse();
    }

    /// <summary>The length of the indicator is the completed fraction of the width of the track, and follows the value and the range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IndicatorLengthFollowsTheValueAndTheRange()
    {
        var bar = HostSized(HalfValue);
        var indicator = Aero2ButtonThemeTests.Part<Grid>(bar, IndicatorGridName);
        var atHalf = indicator.Width;
        bar.Value = QuarterValue;
        var atQuarter = indicator.Width;
        bar.Maximum = CustomMaximum;
        bar.Value = CustomValue;
        var customRange = indicator.Width;
        bar.Minimum = CustomValue;
        var atMinimum = indicator.Width;
        await Assert.That(atHalf).IsEqualTo(HalfWidth);
        await Assert.That(atQuarter).IsEqualTo(QuarterWidth);
        await Assert.That(customRange).IsEqualTo(HalfWidth);
        await Assert.That(atMinimum).IsEqualTo(0.0);
    }

    /// <summary>The indicator takes the length again when the track changes its size.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IndicatorLengthFollowsTheSizeOfTheTrack()
    {
        var bar = HostSized(HalfValue);
        bar.Width = BarWidth + BarWidth;
        bar.Measure(new(BarWidth + BarWidth, BarHeight));
        bar.Arrange(new(0, 0, BarWidth + BarWidth, BarHeight));
        bar.UpdateLayout();
        await Assert.That(Aero2ButtonThemeTests.Part<Grid>(bar, IndicatorGridName).Width).IsEqualTo(BarWidth);
    }

    /// <summary>An indeterminate bar hides the indicator and gives the animation the whole track.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IndeterminateHidesTheIndicatorAndFillsTheTrack()
    {
        var bar = HostSized(QuarterValue);
        bar.IsIndeterminate = true;
        await Assert.That(Aero2ButtonThemeTests.Part<Rectangle>(bar, IndicatorName).Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Aero2ButtonThemeTests.Part<Grid>(bar, IndicatorGridName).Width).IsEqualTo(BarWidth);
        bar.IsIndeterminate = false;
        await Assert.That(Aero2ButtonThemeTests.Part<Rectangle>(bar, IndicatorName).Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Aero2ButtonThemeTests.Part<Grid>(bar, IndicatorGridName).Width).IsEqualTo(QuarterWidth);
    }

    /// <summary>A vertical bar turns the template by minus 90 degrees.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VerticalOrientationRotatesTheTemplate()
    {
        var bar = Aero2ButtonThemeTests.Host(new ProgressBar());
        var root = Aero2ButtonThemeTests.Part<Grid>(bar, RootName);
        var before = root.LayoutTransform;
        bar.Orientation = Orientation.Vertical;
        var turned = (RotateTransform)root.LayoutTransform;
        bar.Orientation = Orientation.Horizontal;
        await Assert.That(before).IsSameReferenceAs(Transform.Identity);
        await Assert.That(turned.Angle).IsEqualTo(VerticalAngle);
        await Assert.That(root.LayoutTransform).IsSameReferenceAs(Transform.Identity);
        await Assert.That(() => bar.Orientation = (Orientation)NoOrientation).Throws<ArgumentException>();
    }

    /// <summary>A bar that is visible and indeterminate enters the indeterminate state, which animates the moving rectangle, and leaves it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndeterminateStateAnimatesTheMovingRectangleOnlyWhileItLasts()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var bar = new ProgressBar { Width = BarWidth, Height = BarHeight, Value = QuarterValue };
            var window = new Window { Content = bar };
            window.Show();
            Apply(bar);
            var root = Aero2ButtonThemeTests.Part<Grid>(bar, RootName);
            var animation = Aero2ButtonThemeTests.Part<Rectangle>(bar, AnimationName);
            var scale = (ScaleTransform)((TransformGroup)animation.RenderTransform).Children[0];
            var group = (VisualStateGroup)VisualStateManager.GetVisualStateGroups(root)[0]!;
            var initial = (group.CurrentState?.Name, scale.ScaleX, animation.RenderTransformOrigin);
            bar.IsIndeterminate = true;
            Tick();
            var running = (group.CurrentState?.Name, scale.ScaleX, animation.RenderTransformOrigin);
            bar.IsIndeterminate = false;
            Tick();
            var stopped = (group.CurrentState?.Name, scale.ScaleX, animation.RenderTransformOrigin);
            window.Close();
            return (initial, running, stopped);
        });
        await Assert.That(result.initial).IsEqualTo(("Determinate", DefaultScale, CenterPoint));
        await Assert.That(result.running.Name).IsEqualTo("Indeterminate");
        await Assert.That(result.running.ScaleX).IsEqualTo(IndeterminateScale);
        await Assert.That(result.running.RenderTransformOrigin).IsNotEqualTo(CenterPoint);
        await Assert.That(result.stopped).IsEqualTo(result.initial);
    }

    /// <summary>Two bars do not share their state groups.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BarsDoNotShareTheirStateGroups()
    {
        var first = Aero2ButtonThemeTests.Host(new ProgressBar());
        var second = Aero2ButtonThemeTests.Host(new ProgressBar());
        var firstGroups = VisualStateManager.GetVisualStateGroups(Aero2ButtonThemeTests.Part<Grid>(first, RootName));
        var secondGroups = VisualStateManager.GetVisualStateGroups(Aero2ButtonThemeTests.Part<Grid>(second, RootName));
        await Assert.That(firstGroups.Count).IsEqualTo(1);
        await Assert.That(firstGroups[0]).IsNotSameReferenceAs(secondGroups[0]);
        await Assert.That(((VisualStateGroup)firstGroups[0]!).States.Count).IsEqualTo(StateCount);
    }

    /// <summary>A template with a glow gives it a gradient of the foreground color while the bar is indeterminate, and a mask for a brush that is no solid color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GlowTakesAGradientOfTheForegroundWhileIndeterminate()
    {
        var bar = new ProgressBar { Width = BarWidth, Height = BarHeight, Template = CreateGlowTemplate(), Foreground = Brushes.Red };
        _ = Aero2ButtonThemeTests.Host(bar);
        var glow = Aero2ButtonThemeTests.Part<Rectangle>(bar, "PART_GlowRect");
        var before = glow.Fill;
        bar.IsIndeterminate = true;
        var gradient = (LinearGradientBrush)glow.Fill!;
        var stops = gradient.GradientStops;
        bar.Foreground = new LinearGradientBrush(Colors.Blue, Colors.Green, 0);
        var masked = glow.OpacityMask as LinearGradientBrush;
        var fill = glow.Fill;
        bar.IsIndeterminate = false;
        await Assert.That(before).IsNull();
        await Assert.That(stops.Count).IsEqualTo(GlowStops);
        await Assert.That(stops[1].Color).IsEqualTo(Colors.Red);
        await Assert.That(stops[0].Color).IsEqualTo(Colors.Transparent);
        await Assert.That(masked).IsNotNull();
        await Assert.That(fill).IsSameReferenceAs(bar.Foreground);
        await Assert.That(glow.OpacityMask).IsNull();
        await Assert.That(glow.Fill).IsNull();
    }

    /// <summary>A bar draws the background and border of its outline, and the indicator with its foreground, and nothing itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BarRendersTheOutlineAndTheIndicator()
    {
        var bar = HostSized(HalfValue);
        using var own = new DrawingRecorder();
        bar.RenderDrawing(own);
        var outline = Aero2ButtonThemeTests.Record((Border)VisualTreeHelper.GetChild(Aero2ButtonThemeTests.Part<Grid>(bar, RootName), 0));
        using var indicator = new DrawingRecorder();
        Aero2ButtonThemeTests.Part<Rectangle>(bar, IndicatorName).RenderDrawing(indicator);
        var fill = (GeometryDrawCommand)indicator.Commands[0];
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(outline.Background).IsEqualTo("#FFE6E6E6");
        await Assert.That(outline.Pen).IsEqualTo("#FFBCBCBC");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(fill.Brush)).IsEqualTo("#FF06B025");
    }

    /// <summary>A visual state manager that leaves a state stops the storyboard of that state and restores the animated value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LeavingAStateStopsItsStoryboard()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var target = new Border { Width = BarWidth, Height = BarHeight };
            var host = new Grid();
            NameScope.SetNameScope(host, new NameScope());
            _ = host.Children.Add(target);
            host.RegisterName(TargetName, target);
            var window = new Window { Content = host };
            window.Show();
            var animation = new DoubleAnimation(Center, 0, new Duration(TimeSpan.FromSeconds(CustomMaximum)));
            Storyboard.SetTargetName(animation, TargetName);
            Storyboard.SetTargetProperty(animation, new(UIElement.OpacityProperty));
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            var group = new VisualStateGroup();
            _ = group.States.Add(new VisualState { Name = "Running", Storyboard = storyboard });
            _ = group.States.Add(new VisualState { Name = "Idle" });
            _ = VisualStateManager.GetVisualStateGroups(host).Add(group);
            _ = VisualStateManager.GoToElementState(host, "Running", false);
            Tick();
            var running = target.Opacity;
            _ = VisualStateManager.GoToElementState(host, "Idle", false);
            Tick();
            var stopped = target.Opacity;
            window.Close();
            return (running, stopped);
        });
        await Assert.That(result.running).IsLessThan(DefaultScale);
        await Assert.That(result.stopped).IsEqualTo(DefaultScale);
    }

    /// <summary>A storyboard whose property path reaches a property of an object that the target holds animates that property.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StoryboardPathReachesIntoATransformOfTheTarget()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var group = new TransformGroup();
            group.Children.Add(new ScaleTransform());
            group.Children.Add(new TranslateTransform());
            var target = new Border { Width = BarWidth, Height = BarHeight, RenderTransform = group };
            var host = new Grid();
            NameScope.SetNameScope(host, new NameScope());
            _ = host.Children.Add(target);
            host.RegisterName(TargetName, target);
            var window = new Window { Content = host };
            window.Show();
            var animation = new DoubleAnimation(CustomValue, 1, new Duration(TimeSpan.FromSeconds(CustomMaximum)));
            Storyboard.SetTargetName(animation, TargetName);
            Storyboard.SetTargetProperty(animation, new("(0).(1)[1].(2)", UIElement.RenderTransformProperty, TransformGroup.ChildrenProperty, TranslateTransform.XProperty));
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            storyboard.Begin(host);
            Tick();
            var live = (TransformGroup)target.RenderTransform;
            var translate = ((TranslateTransform)live.Children[SecondIndex]).X;
            var scale = ((ScaleTransform)live.Children[0]).ScaleX;
            window.Close();
            return (translate, scale);
        });
        await Assert.That(result.translate).IsGreaterThan(0.0);
        await Assert.That(result.scale).IsEqualTo(DefaultScale);
    }

    /// <summary>Lets the dispatcher of the thread deliver the clock ticks of the time that has passed.</summary>
    private static void Tick()
    {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
        Thread.Sleep(TickMilliseconds);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
    }

    /// <summary>Applies the template of a control.</summary>
    /// <param name="control">The control.</param>
    private static void Apply(Control control) => _ = control.ApplyTemplate();

    /// <summary>Hosts a bar of the size of the tests and lays it out.</summary>
    /// <param name="value">The value of the bar.</param>
    /// <returns>The bar.</returns>
    private static ProgressBar HostSized(double value)
    {
        var bar = Aero2ButtonThemeTests.Host(new ProgressBar { Width = BarWidth, Height = BarHeight, Value = value });
        bar.Measure(new(BarWidth, BarHeight));
        bar.Arrange(new(0, 0, BarWidth, BarHeight));
        bar.UpdateLayout();
        return bar;
    }

    /// <summary>Creates a template with a track, an indicator and a glow, as themes other than Aero2 have.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateGlowTemplate()
    {
        var track = new FrameworkElementFactory(typeof(Border), "PART_Track");
        var indicator = new FrameworkElementFactory(typeof(Border), IndicatorGridName);
        indicator.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        var glow = new FrameworkElementFactory(typeof(Rectangle), "PART_GlowRect");
        glow.SetValue(FrameworkElement.WidthProperty, GlowWidth);
        glow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        FrameworkElementFactory root = new(typeof(Grid));
        root.AppendChild(track);
        root.AppendChild(indicator);
        root.AppendChild(glow);
        return new(typeof(ProgressBar)) { VisualTree = root };
    }
}
#endif
