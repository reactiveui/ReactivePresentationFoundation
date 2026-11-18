// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="Frame"/> and <see cref="NavigationWindow"/> from the Aero2 theme dictionary: the template trees, the parts the
/// controls use, the navigation bar with its buttons and journal menu, and the values the triggers give.
/// </summary>
[NotInParallel]
public sealed class Aero2NavigationThemeTests
{
    /// <summary>The width of the hosted window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the hosted window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The padding of the frame of the tests.</summary>
    private const double FramePadding = 7;

    /// <summary>The height of the navigation bar of a frame.</summary>
    private const double FrameBarHeight = 22;

    /// <summary>The height of the navigation bar of a window.</summary>
    private const double WindowBarHeight = 30;

    /// <summary>The count of the columns of the navigation bar.</summary>
    private const int BarColumns = 4;

    /// <summary>The size of a button of the bar.</summary>
    private const double ButtonSize = 24;

    /// <summary>The scale of the chrome of a frame.</summary>
    private const double FrameScale = 0.667;

    /// <summary>The count of the children of the navigation bar: the menu, the flare and the two buttons.</summary>
    private const int BarChildren = 4;

    /// <summary>The count of the entries of the journal menu of a window after two navigations: the current page and one back entry.</summary>
    private const int WindowEntries = 2;

    /// <summary>The count of the stops of the gradients of the circle of an enabled button.</summary>
    private const int CircleStops = 8;

    /// <summary>The count of the stops of the gradient of the circle of a disabled button.</summary>
    private const int DisabledStops = 4;

    /// <summary>The count of the children of the grid of the content and the resize grip.</summary>
    private const int ClientChildren = 2;

    /// <summary>The height of the menu of the bar of a frame.</summary>
    private const double FrameMenuHeight = 16;

    /// <summary>The height of the menu of the bar of a window.</summary>
    private const double WindowMenuHeight = 23;

    /// <summary>The name of the content presenter of a frame.</summary>
    private const string FramePresenterName = "PART_FrameCP";

    /// <summary>The name of the content presenter of a navigation window.</summary>
    private const string WindowPresenterName = "PART_NavWinCP";

    /// <summary>The name of the menu of the navigation bar.</summary>
    private const string MenuName = "NavMenu";

    /// <summary>The name of the resize grip of the template of the window.</summary>
    private const string GripName = "WindowResizeGrip";

    /// <summary>The name of the circle of a button.</summary>
    private const string CircleName = "Circle";

    /// <summary>The padding of the drop down of the bar of a frame.</summary>
    private static readonly Thickness FrameDropDownPadding = new(0, 2, 4, 0);

    /// <summary>The padding of the drop down of the bar of a window.</summary>
    private static readonly Thickness WindowDropDownPadding = new(0, 2, 5, 0);

    /// <summary>The origin of the transform of the arrow of the forward button.</summary>
    private static readonly Point ArrowOrigin = new(0.5, 0);

    /// <summary>The width of the first column of the bar of a window.</summary>
    private static readonly GridLength FirstColumn = new(29);

    /// <summary>The width of the second column of the bar of a window.</summary>
    private static readonly GridLength SecondColumn = new(26);

    /// <summary>The width of the third column of the bar of a window.</summary>
    private static readonly GridLength ThirdColumn = new(17);

    /// <summary>A frame without navigation bar has its content presenter in a border that takes the padding and the border values of the frame.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FrameWithoutTheBarHasABorderAroundTheContentPresenter()
    {
        var content = new Border();
        var frame = Aero2ButtonThemeTests.Host(new Frame { NavigationUIVisibility = NavigationUIVisibility.Hidden, Padding = new(FramePadding), Content = content });
        await Assert.That(DependencyPropertyHelper.GetValueSource(frame, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(frame, 0);
        await Assert.That(border.Padding).IsEqualTo(frame.Padding);
        await Assert.That(border.Background).IsSameReferenceAs(frame.Background);
        await Assert.That(border.BorderThickness).IsEqualTo(frame.BorderThickness);
        var presenter = Aero2ButtonThemeTests.Part<ContentPresenter>(frame, FramePresenterName);
        await Assert.That(border.Child).IsSameReferenceAs(presenter);
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(frame.Template!.FindName(MenuName, frame)).IsNull();
    }

    /// <summary>The navigation bar of a frame shows when the frame asks for it, or owns its journal and leaves the choice to the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FrameShowsTheBarForVisibleOrAutomaticWithItsOwnJournal()
    {
        var visible = Aero2ButtonThemeTests.Host(new Frame { NavigationUIVisibility = NavigationUIVisibility.Visible });
        await Assert.That(visible.Template!.FindName(MenuName, visible)).IsNotNull();
        var owner = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        await Assert.That(owner.Template!.FindName(MenuName, owner)).IsNotNull();
        var parent = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.UsesParentJournal });
        await Assert.That(parent.Template!.FindName(MenuName, parent)).IsNull();
        var hidden = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal, NavigationUIVisibility = NavigationUIVisibility.Hidden });
        await Assert.That(hidden.Template!.FindName(MenuName, hidden)).IsNull();
        visible.NavigationUIVisibility = NavigationUIVisibility.Hidden;
        _ = visible.ApplyTemplate();
        await Assert.That(visible.Template!.FindName(MenuName, visible)).IsNull();
    }

    /// <summary>The navigation bar of a frame is a 22 high grid of the menu, the flare and two scaled buttons above the content presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FrameBarHasTheMenuTheFlareAndTheScaledButtons()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { NavigationUIVisibility = NavigationUIVisibility.Visible });
        var dock = (DockPanel)((Border)VisualTreeHelper.GetChild(frame, 0)).Child;
        var bar = (Grid)dock.Children[0];
        await Assert.That(bar.Height).IsEqualTo(FrameBarHeight);
        await Assert.That(DockPanel.GetDock(bar)).IsEqualTo(Dock.Top);
        await Assert.That(bar.ColumnDefinitions.Count).IsEqualTo(BarColumns);
        await Assert.That(bar.ColumnDefinitions[0].Width).IsEqualTo(GridLength.Auto);
        await Assert.That(bar.Children.Count).IsEqualTo(BarChildren);
        await Assert.That(dock.Children[1]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<ContentPresenter>(frame, FramePresenterName));
        var menu = Aero2ButtonThemeTests.Part<Menu>(frame, MenuName);
        await Assert.That(menu.Height).IsEqualTo(FrameMenuHeight);
        await Assert.That(menu.IsMainMenu).IsFalse();
        await Assert.That(menu.OverridesDefaultStyle).IsTrue();
        await Assert.That(Grid.GetColumnSpan(menu)).IsEqualTo(BarColumns - 1);
        var flare = (ShapePath)bar.Children[1];
        await Assert.That(flare.IsHitTestVisible).IsFalse();
        await Assert.That(((ScaleTransform)flare.LayoutTransform).ScaleX).IsEqualTo(FrameScale);
        var back = (Button)bar.Children[2];
        var forward = (Button)bar.Children[3];
        await Assert.That(Grid.GetColumn(forward)).IsEqualTo(1);
        await Assert.That(((ScaleTransform)back.LayoutTransform).ScaleY).IsEqualTo(FrameScale);
        await Assert.That(((ScaleTransform)forward.LayoutTransform).ScaleX).IsEqualTo(FrameScale);
    }

    /// <summary>The menu of the bar is disabled while the frame has neither a back nor a forward entry, and the buttons follow the commands.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FrameMenuIsEnabledOnceTheJournalHasAnEntry()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        var menu = Aero2ButtonThemeTests.Part<Menu>(frame, MenuName);
        var bar = (Grid)menu.Parent;
        var back = (Button)bar.Children[2];
        await Assert.That(menu.IsEnabled).IsFalse();
        await Assert.That(back.IsEnabled).IsFalse();
        _ = frame.Navigate(new Border());
        _ = frame.Navigate(new Border());
        Requery(frame);
        await Assert.That(frame.CanGoBack).IsTrue();
        await Assert.That(menu.IsEnabled).IsTrue();
        await Assert.That(back.IsEnabled).IsTrue();
    }

    /// <summary>The menu item of the bar lists the forward entries, the current page and the back entries, each with its position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task JournalMenuListsTheEntriesAroundTheCurrentPage()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        var first = new Border();
        _ = frame.Navigate(first);
        _ = frame.Navigate(new Border());
        _ = frame.Navigate(new Border());
        frame.GoBack();
        var menu = Aero2ButtonThemeTests.Part<Menu>(frame, MenuName);
        var dropDown = (MenuItem)menu.Items[0]!;
        await Assert.That(dropDown.Items.Count).IsEqualTo(BarColumns - 1);
        await Assert.That(JournalEntryUnifiedViewConverter.GetJournalEntryPosition((DependencyObject)dropDown.Items[0]!)).IsEqualTo(JournalEntryPosition.Forward);
        await Assert.That(JournalEntryUnifiedViewConverter.GetJournalEntryPosition((DependencyObject)dropDown.Items[1]!)).IsEqualTo(JournalEntryPosition.Current);
        await Assert.That(JournalEntryUnifiedViewConverter.GetJournalEntryPosition((DependencyObject)dropDown.Items[2]!)).IsEqualTo(JournalEntryPosition.Back);
        await Assert.That(dropDown.Padding).IsEqualTo(FrameDropDownPadding);
        await Assert.That(dropDown.OverridesDefaultStyle).IsTrue();
        await Assert.That(dropDown.Width).IsNaN();
    }

    /// <summary>The navigate-journal command, sent with an element that has a journal entry as its data context, navigates to the entry, as the menu items do.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NavigateJournalCommandTakesTheEntryOfTheElement()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        var first = new Border();
        _ = frame.Navigate(first);
        _ = frame.Navigate(new Border());
        var entry = FirstEntry(frame.BackStack);
        var sender = new Border { DataContext = entry };
        await Assert.That(NavigationCommands.NavigateJournal.CanExecute(sender, frame)).IsTrue();
        NavigationCommands.NavigateJournal.Execute(sender, frame);
        await Assert.That(frame.Content).IsSameReferenceAs(first);
        await Assert.That(frame.CanGoForward).IsTrue();
    }

    /// <summary>The back button has the command, takes no focus and draws a circle and an arrow, which turn gray while the button is disabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BackButtonDrawsACircleAndAnArrowAndGraysWhenDisabled()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        var back = (Button)((Grid)Aero2ButtonThemeTests.Part<Menu>(frame, MenuName).Parent).Children[2];
        await Assert.That(back.Command).IsSameReferenceAs(NavigationCommands.BrowseBack);
        await Assert.That(back.Focusable).IsFalse();
        await Assert.That(back.OverridesDefaultStyle).IsTrue();
        var grid = (Grid)VisualTreeHelper.GetChild(back, 0);
        await Assert.That(grid.Width).IsEqualTo(ButtonSize);
        await Assert.That(grid.Height).IsEqualTo(ButtonSize);
        var circle = (Ellipse)grid.Children[0];
        var arrow = (ShapePath)grid.Children[1];
        await Assert.That(circle.StrokeThickness).IsEqualTo(1.0);
        await Assert.That(((LinearGradientBrush)circle.Fill!).GradientStops.Count).IsEqualTo(DisabledStops);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(circle.Stroke)).IsEqualTo("#FFB5BACE");
        await Assert.That(arrow.Stroke).IsTypeOf<SolidColorBrush>();
        await Assert.That(arrow.RenderTransform).IsNotTypeOf<ScaleTransform>();
        _ = frame.Navigate(new Border());
        _ = frame.Navigate(new Border());
        Requery(frame);
        await Assert.That(((LinearGradientBrush)circle.Fill!).GradientStops.Count).IsEqualTo(CircleStops);
        await Assert.That(arrow.Stroke).IsTypeOf<LinearGradientBrush>();
    }

    /// <summary>The circle of an enabled back button takes the hot fill under the pointer, and the pressed fill while it is pressed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BackButtonCircleChangesUnderThePointerAndWhilePressed()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        _ = frame.Navigate(new Border());
        _ = frame.Navigate(new Border());
        Requery(frame);
        var back = (Button)((Grid)Aero2ButtonThemeTests.Part<Menu>(frame, MenuName).Parent).Children[2];
        var circle = Aero2ButtonThemeTests.Part<Ellipse>(back, CircleName);
        var normal = (LinearGradientBrush)circle.Fill!;
        back.DispatchPointerMoved(new(1, 1));
        var hot = (LinearGradientBrush)circle.Fill!;
        await Assert.That(hot).IsNotSameReferenceAs(normal);
        await Assert.That(hot.GradientStops.Count).IsEqualTo(CircleStops);
        await Assert.That(hot.GradientStops[1].Color).IsEqualTo(Color.FromRgb(0xDF, 0xED, 0xF9));
        back.DispatchPointerPressed(new(1, 1));
        var pressed = (LinearGradientBrush)circle.Fill!;
        await Assert.That(pressed).IsNotSameReferenceAs(hot);
        await Assert.That(pressed.GradientStops[0].Color).IsEqualTo(Color.FromRgb(0xC0, 0xD2, 0xF5));
    }

    /// <summary>The forward button has its command and mirrors the arrow of the back button.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ForwardButtonMirrorsTheArrow()
    {
        var frame = Aero2ButtonThemeTests.Host(new Frame { JournalOwnership = JournalOwnership.OwnsJournal });
        var forward = (Button)((Grid)Aero2ButtonThemeTests.Part<Menu>(frame, MenuName).Parent).Children[3];
        await Assert.That(forward.Command).IsSameReferenceAs(NavigationCommands.BrowseForward);
        var arrow = Aero2ButtonThemeTests.Part<ShapePath>(forward, "Arrow");
        await Assert.That(((ScaleTransform)arrow.RenderTransform).ScaleX).IsEqualTo(-1.0);
        await Assert.That(arrow.RenderTransformOrigin).IsEqualTo(ArrowOrigin);
    }

    /// <summary>The template of a navigation window is a border around the bar, and around the content presenter in an adorner decorator with a resize grip.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WindowTemplateHasTheBarTheContentAndTheGrip()
    {
        var window = HostWindow(new() { Content = null });
        await Assert.That(DependencyPropertyHelper.GetValueSource(window, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(window, 0);
        await Assert.That(border.Background).IsSameReferenceAs(window.Background);
        var dock = (DockPanel)border.Child;
        var bar = (Grid)dock.Children[0];
        await Assert.That(bar.Height).IsEqualTo(WindowBarHeight);
        await Assert.That(bar.ColumnDefinitions.Count).IsEqualTo(BarColumns);
        await Assert.That(bar.ColumnDefinitions[0].Width).IsEqualTo(FirstColumn);
        await Assert.That(bar.ColumnDefinitions[1].Width).IsEqualTo(SecondColumn);
        await Assert.That(bar.ColumnDefinitions[2].Width).IsEqualTo(ThirdColumn);
        await Assert.That(bar.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That(((LinearGradientBrush)bar.Background!).GradientStops.Count).IsEqualTo(BarColumns);
        var client = (Grid)dock.Children[1];
        await Assert.That(client.Children.Count).IsEqualTo(ClientChildren);
        var decorator = (AdornerDecorator)client.Children[0];
        var presenter = (ContentPresenter)decorator.Child;
        await Assert.That(presenter.ClipToBounds).IsTrue();
        await Assert.That(window.Template!.FindName(WindowPresenterName, window)).IsSameReferenceAs(presenter);
        var grip = (ResizeGrip)window.Template.FindName(GripName, window)!;
        await Assert.That(client.Children[1]).IsSameReferenceAs(grip);
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(window.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(window.Background).IsSameReferenceAs(SystemColors.WindowBrush);
    }

    /// <summary>The bar of a navigation window goes away with ShowsNavigationUI, and the grip shows only while the window can be resized with it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WindowBarFollowsShowsNavigationUiAndTheGripTheResizeMode()
    {
        var window = HostWindow(new() { ResizeMode = ResizeMode.CanResizeWithGrip });
        var bar = (Grid)window.Template!.FindName("NavChrome", window)!;
        var grip = (ResizeGrip)window.Template.FindName(GripName, window)!;
        await Assert.That(bar.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Visible);
        window.ShowsNavigationUI = false;
        await Assert.That(bar.Visibility).IsEqualTo(Visibility.Collapsed);
        window.WindowState = WindowState.Maximized;
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Collapsed);
        window.WindowState = WindowState.Normal;
        window.ResizeMode = ResizeMode.CanResize;
        await Assert.That(grip.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The menu of the window bar is disabled without a journal, and the window navigates when the buttons run their commands.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WindowMenuAndButtonsFollowTheJournal()
    {
        var window = HostWindow(new());
        var menu = (Menu)window.Template!.FindName(MenuName, window)!;
        await Assert.That(menu.IsEnabled).IsFalse();
        await Assert.That(menu.Height).IsEqualTo(WindowMenuHeight);
        var first = new Border();
        _ = window.Navigate(first);
        _ = window.Navigate(new Border());
        Requery(window);
        await Assert.That(menu.IsEnabled).IsTrue();
        var bar = (Grid)menu.Parent;
        var back = (Button)bar.Children[2];
        await Assert.That(back.IsEnabled).IsTrue();
        var dropDown = (MenuItem)menu.Items[0]!;
        await Assert.That(dropDown.Items.Count).IsEqualTo(WindowEntries);
        await Assert.That(dropDown.Padding).IsEqualTo(WindowDropDownPadding);
        var entry = FirstEntry(window.BackStack);
        NavigationCommands.NavigateJournal.Execute(new Border { DataContext = entry }, window);
        await Assert.That(window.Content).IsSameReferenceAs(first);
    }

    /// <summary>The window presents its content in the content presenter of its template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WindowPresentsItsContentInThePresenter()
    {
        var content = new Border();
        var window = HostWindow(new());
        _ = window.Navigate(content);
        var presenter = (ContentPresenter)window.Template!.FindName(WindowPresenterName, window)!;
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(window.Content).IsSameReferenceAs(content);
    }

    /// <summary>Gets the first entry of a journal stack.</summary>
    /// <param name="stack">The stack.</param>
    /// <returns>The first entry.</returns>
    private static JournalEntry FirstEntry(System.Collections.IEnumerable stack)
    {
        var enumerator = stack.GetEnumerator();
        return enumerator.MoveNext() ? (JournalEntry)enumerator.Current : throw new InvalidOperationException("The stack is empty.");
    }

    /// <summary>Delivers the deferred notification that the routed commands may have changed their eligibility.</summary>
    /// <param name="target">The element whose dispatcher owns the notification.</param>
    private static void Requery(UIElement target)
    {
        CommandManager.InvalidateRequerySuggested();
        target.Dispatcher.Pump();
    }

    /// <summary>Hosts a navigation window as the window tests do.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The navigation window, laid out.</returns>
    private static NavigationWindow HostWindow(NavigationWindow window)
    {
        window.Visibility = Visibility.Visible;
        window.BeginInit();
        window.EndInit();
        _ = window.ApplyTemplate();
        window.SetClientSize(new(WindowWidth, WindowHeight));
        return window;
    }
}
#endif
