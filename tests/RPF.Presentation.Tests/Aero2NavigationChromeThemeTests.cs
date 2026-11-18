// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the two styles that the Aero2 theme dictionary keeps under <see cref="SystemParameters.NavigationChromeStyleKey"/> and
/// <see cref="SystemParameters.NavigationChromeDownLevelStyleKey"/> for <see cref="NavigationWindow"/>: the templates, the green buttons and the drop downs.
/// </summary>
[NotInParallel]
public sealed class Aero2NavigationChromeThemeTests
{
    /// <summary>The width of the hosted window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the hosted window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The height of the bar.</summary>
    private const double BarHeight = 30;

    /// <summary>The width of a button of the bar.</summary>
    private const double ButtonWidth = 40;

    /// <summary>The width of the drop down of a button.</summary>
    private const double DropDownWidth = 10;

    /// <summary>The size of the grid of the circle.</summary>
    private const double CircleSize = 50;

    /// <summary>The count of the lines of the frame of a button, and of its children before the content.</summary>
    private const int EdgeCount = 4;

    /// <summary>The count of the entries of the back drop down after two navigations: the current page is not in the stack.</summary>
    private const int BackEntries = 1;

    /// <summary>The count of the columns of the content of a button.</summary>
    private const int ColumnCount = 2;

    /// <summary>The thickness of the stroke of the circle.</summary>
    private const double CircleThickness = 2;

    /// <summary>The horizontal shift of the arrow of the back button.</summary>
    private const double BackShift = 11.5;

    /// <summary>The horizontal shift of the arrow of the forward button.</summary>
    private const double ForwardShift = 8.5;

    /// <summary>The shift of the arrow of a pressed button, horizontal.</summary>
    private const double PressedX = 10;

    /// <summary>The shift of the arrow of a pressed button, vertical.</summary>
    private const double PressedY = 12;

    /// <summary>The vertical shift of the shine of a pressed button.</summary>
    private const double ShineShift = 2;

    /// <summary>The name of the content presenter of the templates.</summary>
    private const string PresenterName = "PART_NavWinCP";

    /// <summary>The name of the circle of a button.</summary>
    private const string CircleName = "EllipseBackground";

    /// <summary>The name of the shine of a button.</summary>
    private const string ShineName = "EllipseShine";

    /// <summary>The name of the arrow of a button.</summary>
    private const string ArrowName = "Arrow";

    /// <summary>The name of the menu item of a button.</summary>
    private const string MenuItemName = "NavWinMenu";

    /// <summary>The end of the gradient of the bar.</summary>
    private static readonly Point BarEnd = new(1, 0);

    /// <summary>The margin of the grid of the circle.</summary>
    private static readonly Thickness CircleMargin = new(15, 0, 0, 0);

    /// <summary>The margin of the shine of the back button.</summary>
    private static readonly Thickness BackShineMargin = new(5, 5, 5, 15);

    /// <summary>The margin of the shine of the forward button.</summary>
    private static readonly Thickness ForwardShineMargin = new(5, 3, 5, 15);

    /// <summary>The style of the theme for a window without a bar has the colors of the system and a border around the content in an adorner decorator.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PlainStyleHasTheColorsAndTheContentInABorder()
    {
        var window = HostWindow(SystemParameters.NavigationChromeStyleKey);
        await Assert.That(window.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(window.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        var border = (Border)VisualTreeHelper.GetChild(window, 0);
        await Assert.That(border.Background).IsSameReferenceAs(window.Background);
        await Assert.That(border.BorderThickness).IsEqualTo(window.BorderThickness);
        var decorator = (AdornerDecorator)border.Child;
        var presenter = (ContentPresenter)decorator.Child;
        await Assert.That(presenter.ClipToBounds).IsTrue();
        await Assert.That(window.Template!.FindName(PresenterName, window)).IsSameReferenceAs(presenter);
    }

    /// <summary>The down level style has a gray bar with two buttons of fixed width above the content, which follow the journal of the window.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DownLevelStyleHasTheBarWithTwoButtonsThatFollowTheJournal()
    {
        var window = HostWindow(SystemParameters.NavigationChromeDownLevelStyleKey);
        var border = (Border)VisualTreeHelper.GetChild(window, 0);
        var dock = (DockPanel)border.Child;
        var bar = (Grid)dock.Children[0];
        await Assert.That(DockPanel.GetDock(bar)).IsEqualTo(Dock.Top);
        await Assert.That(bar.Height).IsEqualTo(BarHeight);
        var gradient = (LinearGradientBrush)bar.Background!;
        await Assert.That(gradient.GradientStops[0].Color).IsEqualTo(Colors.Silver);
        await Assert.That(gradient.GradientStops[1].Color).IsEqualTo(Colors.White);
        await Assert.That(gradient.EndPoint).IsEqualTo(BarEnd);
        var buttons = (DockPanel)bar.Children[0];
        await Assert.That(buttons.LastChildFill).IsFalse();
        var back = (Button)buttons.Children[0];
        var forward = (Button)buttons.Children[1];
        await Assert.That(back.Width).IsEqualTo(ButtonWidth);
        await Assert.That(DockPanel.GetDock(forward)).IsEqualTo(Dock.Left);
        await Assert.That(back.Command).IsSameReferenceAs(NavigationCommands.BrowseBack);
        await Assert.That(forward.Command).IsSameReferenceAs(NavigationCommands.BrowseForward);
        await Assert.That(back.Focusable).IsFalse();
        await Assert.That(back.IsEnabled).IsFalse();
        var content = (Border)dock.Children[1];
        await Assert.That(content.Child).IsTypeOf<AdornerDecorator>();
        _ = window.Navigate(new Border());
        _ = window.Navigate(new Border());
        Requery(window);
        await Assert.That(back.IsEnabled).IsTrue();
        await Assert.That(forward.IsEnabled).IsFalse();
    }

    /// <summary>The down level style takes the template without the bar once the window stops showing its navigation interface.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DownLevelStyleLosesTheBarWithShowsNavigationUi()
    {
        var window = HostWindow(SystemParameters.NavigationChromeDownLevelStyleKey);
        await Assert.That(((Border)VisualTreeHelper.GetChild(window, 0)).Child).IsTypeOf<DockPanel>();
        window.ShowsNavigationUI = false;
        _ = window.ApplyTemplate();
        await Assert.That(((Border)VisualTreeHelper.GetChild(window, 0)).Child).IsTypeOf<AdornerDecorator>();
    }

    /// <summary>The back button has the frame lines, a viewbox with the green circle, the shine and the arrow, and the menu that drops down the back stack.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BackButtonHasTheCircleTheShineTheArrowAndTheDropDown()
    {
        var window = HostWindow(SystemParameters.NavigationChromeDownLevelStyleKey);
        var back = BarButton(window, 0);
        var root = (DockPanel)VisualTreeHelper.GetChild(back, 0);
        await Assert.That(root.Children.Count).IsEqualTo(EdgeCount + 1);
        foreach (var name in new[] { "R1", "B1", "L1", "T1", "R2", "B2", "L2", "T2" })
        {
            await Assert.That(Aero2ButtonThemeTests.Part<Rectangle>(back, name).Visibility).IsEqualTo(Visibility.Hidden);
        }

        var content = (Grid)root.Children[EdgeCount];
        await Assert.That(content.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(content.ColumnDefinitions[1].Width).IsEqualTo(GridLength.Auto);
        var box = (Viewbox)content.Children[0];
        var grid = (Grid)box.Child;
        await Assert.That(grid.Width).IsEqualTo(CircleSize);
        await Assert.That(grid.Margin).IsEqualTo(CircleMargin);
        var circle = Aero2ButtonThemeTests.Part<Ellipse>(back, CircleName);
        await Assert.That(circle.StrokeThickness).IsEqualTo(CircleThickness);
        await Assert.That(((LinearGradientBrush)circle.Fill!).GradientStops[0].Color).IsEqualTo(Colors.White);
        await Assert.That(Aero2ButtonThemeTests.Part<Ellipse>(back, ShineName).Margin).IsEqualTo(BackShineMargin);
        var arrow = Aero2ButtonThemeTests.Part<ShapePath>(back, ArrowName);
        await Assert.That(ColorString(arrow.Stroke)).IsEqualTo("#FF086403");
        await Assert.That(((TransformGroup)arrow.RenderTransform).Children[1]).IsTypeOf<TranslateTransform>();
        await Assert.That(((TranslateTransform)((TransformGroup)arrow.RenderTransform).Children[1]).X).IsEqualTo(BackShift);
        var dropDown = (DockPanel)content.Children[1];
        await Assert.That(((Grid)dropDown.Children[EdgeCount]).Width).IsEqualTo(DropDownWidth);
        var item = Aero2ButtonThemeTests.Part<MenuItem>(back, MenuItemName);
        await Assert.That(item.ItemContainerStyle).IsNotNull();
    }

    /// <summary>The forward button mirrors the arrow of the back button with its own geometry and offsets.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ForwardButtonHasItsOwnArrowAndShine()
    {
        var window = HostWindow(SystemParameters.NavigationChromeDownLevelStyleKey);
        var back = BarButton(window, 0);
        var forward = BarButton(window, 1);
        var backArrow = Aero2ButtonThemeTests.Part<ShapePath>(back, ArrowName);
        var forwardArrow = Aero2ButtonThemeTests.Part<ShapePath>(forward, ArrowName);
        await Assert.That(StartOf(forwardArrow)).IsGreaterThan(StartOf(backArrow));
        await Assert.That(((TranslateTransform)((TransformGroup)forwardArrow.RenderTransform).Children[1]).X).IsEqualTo(ForwardShift);
        await Assert.That(Aero2ButtonThemeTests.Part<Ellipse>(forward, ShineName).Margin).IsEqualTo(ForwardShineMargin);
    }

    /// <summary>A button fills its circle gray while disabled, green under the pointer, and moves the arrow and the shine while pressed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonTriggersChangeTheCircleTheLinesAndTheArrow()
    {
        var window = HostWindow(SystemParameters.NavigationChromeDownLevelStyleKey);
        var back = BarButton(window, 0);
        var circle = Aero2ButtonThemeTests.Part<Ellipse>(back, CircleName);
        await Assert.That(((LinearGradientBrush)circle.Fill!).GradientStops[0].Color).IsEqualTo(Colors.White);
        _ = window.Navigate(new Border());
        _ = window.Navigate(new Border());
        Requery(window);
        await Assert.That(((LinearGradientBrush)circle.Fill!).GradientStops[0].Color).IsEqualTo(Color.FromRgb(0xB3, 0xE2, 0xA2));
        back.DispatchPointerMoved(new(1, 1));
        await Assert.That(((LinearGradientBrush)circle.Fill!).GradientStops[0].Color).IsEqualTo(Color.FromRgb(0x25, 0xB4, 0x0E));
        foreach (var name in new[] { "R1", "B1", "L1", "T1" })
        {
            await Assert.That(Aero2ButtonThemeTests.Part<Rectangle>(back, name).Visibility).IsEqualTo(Visibility.Visible);
        }

        back.DispatchPointerPressed(new(1, 1));
        var arrow = Aero2ButtonThemeTests.Part<ShapePath>(back, ArrowName);
        var move = (TranslateTransform)((TransformGroup)arrow.RenderTransform).Children[1];
        await Assert.That(move.X).IsEqualTo(PressedX);
        await Assert.That(move.Y).IsEqualTo(PressedY);
        await Assert.That(((TranslateTransform)Aero2ButtonThemeTests.Part<Ellipse>(back, ShineName).RenderTransform).Y).IsEqualTo(ShineShift);
    }

    /// <summary>The drop down of the back button lists the back stack, and its items navigate the journal with their own element as the parameter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DropDownListsTheBackStackAndItsItemsNavigate()
    {
        var window = new NavigationWindow { Visibility = Visibility.Visible };
        window.Style = (Style)window.FindResource(SystemParameters.NavigationChromeDownLevelStyleKey);
        window.BeginInit();
        window.EndInit();
        var first = new Border();
        _ = window.Navigate(first);
        _ = window.Navigate(new Border());
        _ = window.ApplyTemplate();
        window.SetClientSize(new(WindowWidth, WindowHeight));
        Requery(window);
        var back = BarButton(window, 0);
        var item = Aero2ButtonThemeTests.Part<MenuItem>(back, MenuItemName);
        await Assert.That(item.Items.Count).IsEqualTo(BackEntries);
        var style = item.ItemContainerStyle!;
        await Assert.That(StyleValue(style, MenuItem.CommandProperty)).IsSameReferenceAs(NavigationCommands.NavigateJournal);
        await Assert.That(StyleValue(style, MenuItem.CommandTargetProperty)).IsTypeOf<Binding>();
        await Assert.That(StyleValue(style, MenuItem.CommandParameterProperty)).IsTypeOf<Binding>();
        await Assert.That(StyleValue(style, HeaderedItemsControl.HeaderProperty)).IsTypeOf<Binding>();
        var entry = item.Items[0]!;
        NavigationCommands.NavigateJournal.Execute(new MenuItem { DataContext = entry }, window);
        await Assert.That(window.Content).IsSameReferenceAs(first);
    }

    /// <summary>Gets the value that a style sets for a property.</summary>
    /// <param name="style">The style.</param>
    /// <param name="property">The property.</param>
    /// <returns>The value of the setter, or null.</returns>
    private static object? StyleValue(Style style, DependencyProperty property)
    {
        foreach (var candidate in style.Setters)
        {
            if (candidate is Setter setter && setter.Property == property)
            {
                return setter.Value;
            }
        }

        return null;
    }

    /// <summary>Gets the horizontal start of the outline of an arrow.</summary>
    /// <param name="arrow">The arrow.</param>
    /// <returns>The horizontal start of its first figure.</returns>
    private static double StartOf(ShapePath arrow) => arrow.Data!.GetFlattenedPathGeometry().Figures[0].StartPoint.X;

    /// <summary>Gets a button of the bar of the down level template.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The index of the button.</param>
    /// <returns>The button.</returns>
    private static Button BarButton(NavigationWindow window, int index)
    {
        var dock = (DockPanel)((Border)VisualTreeHelper.GetChild(window, 0)).Child;
        return (Button)((DockPanel)((Grid)dock.Children[0]).Children[0]).Children[index];
    }

    /// <summary>Describes a brush by its color.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The color in #AARRGGBB notation, or null.</returns>
    private static string? ColorString(Brush? brush) => Aero2ButtonThemeTests.ColorOf(brush);

    /// <summary>Delivers the deferred notification that the routed commands may have changed their eligibility.</summary>
    /// <param name="target">The element whose dispatcher owns the notification.</param>
    private static void Requery(UIElement target)
    {
        CommandManager.InvalidateRequerySuggested();
        target.Dispatcher.Pump();
    }

    /// <summary>Hosts a navigation window with the style of the theme under a key, and lays it out.</summary>
    /// <param name="styleKey">The key of the style.</param>
    /// <returns>The navigation window.</returns>
    private static NavigationWindow HostWindow(ResourceKey styleKey)
    {
        var window = new NavigationWindow { Visibility = Visibility.Visible };
        window.Style = (Style)window.FindResource(styleKey);
        window.BeginInit();
        window.EndInit();
        _ = window.ApplyTemplate();
        window.SetClientSize(new(WindowWidth, WindowHeight));
        return window;
    }
}
#endif
