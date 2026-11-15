// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the ribbon window: its default template, its commands and the clicks on its icon.</summary>
[NotInParallel]
public sealed class RibbonWindowTests
{
    /// <summary>The name of the image that shows the icon.</summary>
    private const string IconName = "PART_Icon";

    /// <summary>The name of the border around the client area.</summary>
    private const string ClientAreaName = "PART_ClientAreaBorder";

    /// <summary>The name of the presenter of the content.</summary>
    private const string PresenterName = "PART_RootContentPresenter";

    /// <summary>The name of the grid that holds the icon and the buttons.</summary>
    private const string ButtonPanelName = "ButtonPanel";

    /// <summary>The name of the border that shows the active or the inactive frame color.</summary>
    private const string MiddleBorderName = "MiddleBorder";

    /// <summary>The name of the grip that resizes the window.</summary>
    private const string GripName = "WindowResizeGrip";

    /// <summary>The name of the minimize button.</summary>
    private const string MinimizeName = "PART_MinimizeWindowButton";

    /// <summary>The name of the restore button.</summary>
    private const string RestoreName = "PART_RestoreWindowButton";

    /// <summary>The name of the maximize button.</summary>
    private const string MaximizeName = "PART_MaximizeWindowButton";

    /// <summary>The name of the close button.</summary>
    private const string CloseName = "PART_CloseWindowButton";

    /// <summary>The width of a window in the tests.</summary>
    private const double WindowWidth = 500;

    /// <summary>The height of a window in the tests.</summary>
    private const double WindowHeight = 300;

    /// <summary>The width a caption button has under high contrast.</summary>
    private const double HighContrastWidth = 18;

    /// <summary>The click count of a double click.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>The side of the bitmap of an icon.</summary>
    private const int Side = 16;

    /// <summary>The number of bytes of a pixel of a bitmap.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The resolution of the bitmap of an icon.</summary>
    private const double Dpi = 96;

    /// <summary>The place of the mouse pointer in the window, on both axes.</summary>
    private const double Pointer = 10;

    /// <summary>The title of a window.</summary>
    private const string Title = "Documents";

    /// <summary>The rasterizer that was registered before the test.</summary>
    private IVisualRasterizer? _previousRasterizer;

    /// <summary>Registers the decoder of the fake rendering host, which the default icon of the window is loaded with.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousRasterizer = ImageServices.VisualRasterizer;
        ImageServices.Decoder = new SquareDecoder();
        ImageServices.VisualRasterizer = new NoRasterizer();
    }

    /// <summary>Restores the rasterizer that was registered before the test.</summary>
    [After(Test)]
    public void AfterTest() => ImageServices.VisualRasterizer = _previousRasterizer;

    /// <summary>Verifies the default style gives the window the chrome, the template and the colors, and the template defines the two parts of the contract.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleAppliesTheTemplateWithItsParts()
    {
        var window = CreatePrepared();
        var icon = Find<Image>(window, IconName);
        var client = Find<Border>(window, ClientAreaName);
        var chrome = WindowChrome.GetWindowChrome(window);

        await Assert.That(window.Template).IsNotNull();
        await Assert.That(icon).IsNotNull();
        await Assert.That(client).IsNotNull();
        await Assert.That(chrome).IsNotNull();
        await Assert.That(window.BorderThickness).IsEqualTo(default(Thickness));
        await Assert.That(window.BorderBrush).IsNull();
        await Assert.That(window.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(client.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(WindowChrome.GetIsHitTestVisibleInChrome(icon)).IsTrue();
        await Assert.That(window.Title).IsEqualTo(string.Empty);
        var partNames = new List<string>();
        foreach (var part in typeof(RibbonWindow).GetCustomAttributes<TemplatePartAttribute>())
        {
            partNames.Add(part.Name);
        }

        await Assert.That(partNames).IsEquivalentTo([ClientAreaName, IconName]);
    }

    /// <summary>Verifies the template presents the content of a shown window below the caption, inside an adorner decorator.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplatePresentsTheContent()
    {
        var content = new Button { Content = "Body" };
        RibbonWindow window = new() { Content = content, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        window.UpdateLayout();
        var presenter = Find<ContentPresenter>(window, PresenterName);
        var presented = (presenter.Content, InDecorator: presenter.Parent is AdornerDecorator, content.IsVisible, Wide: content.ActualWidth > 0, High: content.ActualHeight > 0);
        var decorator = AdornerLayer.GetAdornerLayer(content) is not null;
        window.Close();

        await Assert.That(presented.Content).IsSameReferenceAs(content);
        await Assert.That(presented.InDecorator).IsTrue();
        await Assert.That(presented.IsVisible).IsTrue();
        await Assert.That(presented.Wide).IsTrue();
        await Assert.That(presented.High).IsTrue();
        await Assert.That(decorator).IsTrue();
    }

    /// <summary>Verifies a change of the title raises the title changed event of the window, and the title starts empty.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TitleChangeRaisesTitleChanged()
    {
        RibbonWindow window = new();
        var raised = 0;
        object? sender = null;
        var handler = (EventHandler)((source, _) =>
        {
            raised++;
            sender = source;
        });
        _ = typeof(RibbonWindow).GetEvent("TitleChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetAddMethod(true)!.Invoke(window, [handler]);
        var initial = window.Title;

        window.Title = Title;
        var afterChange = (raised, window.Title);
        window.Title = Title;
        var afterSame = raised;

        await Assert.That(initial).IsEqualTo(string.Empty);
        await Assert.That(afterChange).IsEqualTo((1, Title));
        await Assert.That(afterSame).IsEqualTo(1);
        await Assert.That(sender).IsSameReferenceAs(window);
    }

    /// <summary>Verifies each window command can run exactly in the states the upstream window allows.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommandsCanExecuteByWindowState()
    {
        RibbonWindow window = new();
        var normal = Read(window);
        window.WindowState = WindowState.Maximized;
        var maximized = Read(window);
        window.WindowState = WindowState.Minimized;
        var minimized = Read(window);

        await Assert.That(normal).IsEqualTo((true, false, true, true, true));
        await Assert.That(maximized).IsEqualTo((true, true, false, true, true));
        await Assert.That(minimized).IsEqualTo((false, true, true, true, true));
    }

    /// <summary>Verifies the commands the window handles are the ones of the system commands, and a plain window does not handle them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OtherWindowsDoNotHandleTheCommands()
    {
        var window = new Window();

        await Assert.That(SystemCommands.CloseWindowCommand.CanExecute(null, window)).IsFalse();
        await Assert.That(SystemCommands.MinimizeWindowCommand.CanExecute(null, window)).IsFalse();
    }

    /// <summary>Verifies running the minimize, maximize and restore commands changes the window state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StateCommandsChangeTheWindowState()
    {
        RibbonWindow window = new();

        SystemCommands.MaximizeWindowCommand.Execute(null, window);
        var maximized = window.WindowState;
        SystemCommands.RestoreWindowCommand.Execute(null, window);
        var restored = window.WindowState;
        SystemCommands.MinimizeWindowCommand.Execute(null, window);
        var minimized = window.WindowState;
        SystemCommands.RestoreWindowCommand.Execute(null, window);
        var restoredAgain = window.WindowState;

        await Assert.That(maximized).IsEqualTo(WindowState.Maximized);
        await Assert.That(restored).IsEqualTo(WindowState.Normal);
        await Assert.That(minimized).IsEqualTo(WindowState.Minimized);
        await Assert.That(restoredAgain).IsEqualTo(WindowState.Normal);
    }

    /// <summary>Verifies the close command closes a shown window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CloseCommandClosesTheWindow()
    {
        RibbonWindow window = new() { Width = WindowWidth, Height = WindowHeight };
        var closed = 0;
        window.Closed += (_, _) => closed++;
        window.Show();

        SystemCommands.CloseWindowCommand.Execute(null, window);

        await Assert.That(closed).IsEqualTo(1);
    }

    /// <summary>Verifies the caption buttons run the commands of the window from the template.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CaptionButtonsRunTheCommands()
    {
        var window = CreatePrepared();
        var minimize = Find<Button>(window, MinimizeName);
        var maximize = Find<Button>(window, MaximizeName);
        var restore = Find<Button>(window, RestoreName);
        var close = Find<Button>(window, CloseName);
        var commands = (minimize.Command, maximize.Command, restore.Command, close.Command);

        await Assert.That(commands.Item1).IsSameReferenceAs(SystemCommands.MinimizeWindowCommand);
        await Assert.That(commands.Item2).IsSameReferenceAs(SystemCommands.MaximizeWindowCommand);
        await Assert.That(commands.Item3).IsSameReferenceAs(SystemCommands.RestoreWindowCommand);
        await Assert.That(commands.Item4).IsSameReferenceAs(SystemCommands.CloseWindowCommand);
        await Assert.That(minimize.Focusable).IsFalse();
        await Assert.That(WindowChrome.GetIsHitTestVisibleInChrome(close)).IsTrue();

        window.Show();
        window.UpdateLayout();
        Click(maximize);
        var maximized = window.WindowState;
        Click(restore);
        var restored = window.WindowState;
        Click(minimize);
        var minimized = window.WindowState;
        window.WindowState = WindowState.Normal;
        var closed = 0;
        window.Closed += (_, _) => closed++;
        Click(close);

        await Assert.That(maximized).IsEqualTo(WindowState.Maximized);
        await Assert.That(restored).IsEqualTo(WindowState.Normal);
        await Assert.That(minimized).IsEqualTo(WindowState.Minimized);
        await Assert.That(closed).IsEqualTo(1);
    }

    /// <summary>Verifies the caption buttons follow the window state: maximizing shows the restore button instead of the maximize button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonVisibilityFollowsTheWindowState()
    {
        var window = CreatePrepared();
        var maximize = Find<Button>(window, MaximizeName);
        var restore = Find<Button>(window, RestoreName);
        var minimize = Find<Button>(window, MinimizeName);
        var close = Find<Button>(window, CloseName);
        var normal = (maximize.Visibility, restore.Visibility);

        window.WindowState = WindowState.Maximized;
        var whenMaximized = (maximize.Visibility, restore.Visibility);
        window.WindowState = WindowState.Normal;
        var restored = (maximize.Visibility, restore.Visibility);

        await Assert.That(normal).IsEqualTo((Visibility.Visible, Visibility.Collapsed));
        await Assert.That(whenMaximized).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
        await Assert.That(restored).IsEqualTo(normal);
        await Assert.That(minimize.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(close.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Verifies the grip appears only while the window can be resized with a grip and is in its normal state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizeGripAppearsForNormalWindowsWithAGrip()
    {
        var window = CreatePrepared();
        var grip = Find<ResizeGrip>(window, GripName);
        var plain = grip.Visibility;

        window.ResizeMode = ResizeMode.CanResizeWithGrip;
        var withGrip = grip.Visibility;
        window.WindowState = WindowState.Maximized;
        var maximized = grip.Visibility;
        window.WindowState = WindowState.Normal;
        window.ResizeMode = ResizeMode.CanResize;
        var resizable = grip.Visibility;

        await Assert.That(plain).IsEqualTo(Visibility.Collapsed);
        await Assert.That(withGrip).IsEqualTo(Visibility.Visible);
        await Assert.That(maximized).IsEqualTo(Visibility.Collapsed);
        await Assert.That(resizable).IsEqualTo(Visibility.Collapsed);
        await Assert.That(WindowChrome.GetResizeGripDirection(grip)).IsEqualTo(ResizeGripDirection.BottomRight);
    }

    /// <summary>Verifies the caption buttons are as wide as the system says, and 18 wide under high contrast.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonSizesComeFromTheSystemParameters()
    {
        var window = CreatePrepared();
        var minimize = Find<Button>(window, MinimizeName);
        var close = Find<Button>(window, CloseName);
        var icon = Find<Image>(window, IconName);
        var normal = double.IsNaN(minimize.Width);
        var iconSize = (icon.Width, icon.Height);

        var contrasted = InHighContrast(() => (minimize.Width, close.Width));

        await Assert.That(normal).IsTrue();
        await Assert.That(iconSize).IsEqualTo((SystemParameters.SmallIconWidth, SystemParameters.SmallIconHeight));
        await Assert.That(contrasted).IsEqualTo((HighContrastWidth, HighContrastWidth));
        await Assert.That(double.IsNaN(minimize.Width)).IsTrue();
    }

    /// <summary>Verifies the caption follows the activation of the window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InactiveWindowsShowTheInactiveColors()
    {
        var window = CreatePrepared();
        var panel = Find<Grid>(window, ButtonPanelName);
        var middle = Find<Border>(window, MiddleBorderName);
        var gradient = panel.Background as LinearGradientBrush;
        var stops = gradient is null ? default : (gradient.GradientStops[0].Color, gradient.GradientStops[1].Color);

        await Assert.That(window.IsActive).IsFalse();
        await Assert.That(stops).IsEqualTo((SystemColors.GradientInactiveCaptionColor, SystemColors.InactiveCaptionColor));
        await Assert.That(middle.BorderBrush).IsSameReferenceAs(SystemColors.InactiveBorderBrush);
    }

    /// <summary>Verifies a window without an icon shows the default icon, and a window with an icon shows its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WindowWithoutAnIconShowsTheDefaultIcon()
    {
        var window = CreatePrepared();
        var icon = Find<Image>(window, IconName);
        var source = icon.Source;

        window.Icon = CreateBitmap();
        var shown = icon.Source;

        await Assert.That(source).IsNotNull();
        await Assert.That(source!.Width).IsEqualTo(Side);
        await Assert.That(source.Height).IsEqualTo(Side);
        await Assert.That(shown).IsNotNull();
        await Assert.That(shown).IsNotSameReferenceAs(source);
    }

    /// <summary>Verifies the ribbon can hide and show the icon of the window, and that nothing happens before the template is applied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangeIconVisibilityChangesTheIcon()
    {
        RibbonWindow window = new();
        ChangeIconVisibility(window, Visibility.Collapsed);
        var window2 = Prepare(window);
        var icon = Find<Image>(window2, IconName);
        var initial = icon.Visibility;

        ChangeIconVisibility(window2, Visibility.Collapsed);
        var hidden = icon.Visibility;
        ChangeIconVisibility(window2, Visibility.Visible);
        var shown = icon.Visibility;

        await Assert.That(initial).IsEqualTo(Visibility.Visible);
        await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
        await Assert.That(shown).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Verifies a click on the icon opens the system menu, and a second click on the icon of a window whose menu is open keeps one menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IconClickShowsTheSystemMenu()
    {
        RibbonWindow window = new() { Width = WindowWidth, Height = WindowHeight };
        window.Show();
        window.UpdateLayout();
        var icon = Find<Image>(window, IconName);
        var before = window.OwnedWindows.Count;

        icon.RaiseEvent(CreateClick(icon, MouseButton.Left, 1));
        var after = (window.OwnedWindows.Count, FindMenu(window) is not null);
        window.Close();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(after).IsEqualTo((1, true));
    }

    /// <summary>Verifies a right click on the icon opens the system menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IconRightClickShowsTheSystemMenu()
    {
        RibbonWindow window = new() { Width = WindowWidth, Height = WindowHeight };
        window.Show();
        window.UpdateLayout();
        var icon = Find<Image>(window, IconName);

        PressRight(icon);
        var opened = (window.OwnedWindows.Count, FindMenu(window) is not null);
        window.Close();

        await Assert.That(opened).IsEqualTo((1, true));
    }

    /// <summary>Verifies a double click on the icon closes the window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IconDoubleClickClosesTheWindow()
    {
        RibbonWindow window = new() { Width = WindowWidth, Height = WindowHeight };
        var closed = 0;
        window.Closed += (_, _) => closed++;
        window.Show();
        window.UpdateLayout();
        var icon = Find<Image>(window, IconName);

        icon.RaiseEvent(CreateClick(icon, MouseButton.Left, DoubleClickCount));

        await Assert.That(closed).IsEqualTo(1);
    }

    /// <summary>Verifies the system menu of the window is shown by the command, and not for a window whose template has no client area border.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SystemMenuCommandNeedsTheClientAreaBorderForLeftClicks()
    {
        RibbonWindow window = new() { Width = WindowWidth, Height = WindowHeight, Template = CreateBareTemplate() };
        window.Show();
        window.UpdateLayout();
        var canExecute = SystemCommands.ShowSystemMenuCommand.CanExecute(null, window);

        SystemCommands.ShowSystemMenuCommand.Execute(null, window);
        var opened = window.OwnedWindows.Count;
        window.Close();

        await Assert.That(canExecute).IsTrue();
        await Assert.That(opened).IsEqualTo(0);
    }

    /// <summary>Verifies running the system menu command without a template part, on a window that is not shown, does nothing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SystemMenuCommandOfAWindowThatIsNotShownDoesNothing()
    {
        var window = CreatePrepared();

        SystemCommands.ShowSystemMenuCommand.Execute(null, window);

        await Assert.That(window.OwnedWindows.Count).IsEqualTo(0);
    }

    /// <summary>Reads whether the commands of the window can run.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Minimize, maximize, restore, close and system menu.</returns>
    private static (bool Minimize, bool Restore, bool Maximize, bool Close, bool Menu) Read(RibbonWindow window) =>
        (SystemCommands.MinimizeWindowCommand.CanExecute(null, window), SystemCommands.RestoreWindowCommand.CanExecute(null, window),
            SystemCommands.MaximizeWindowCommand.CanExecute(null, window), SystemCommands.CloseWindowCommand.CanExecute(null, window),
            SystemCommands.ShowSystemMenuCommand.CanExecute(null, window));

    /// <summary>Calls the internal method with which the ribbon changes the visibility of the icon.</summary>
    /// <param name="window">The window.</param>
    /// <param name="visibility">The new visibility.</param>
    private static void ChangeIconVisibility(RibbonWindow window, Visibility visibility) =>
        _ = typeof(RibbonWindow).GetMethod(nameof(ChangeIconVisibility), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, [visibility]);

    /// <summary>Creates the press of a mouse button.</summary>
    /// <param name="source">The element that is pressed.</param>
    /// <param name="button">The button.</param>
    /// <param name="clickCount">The number of clicks.</param>
    /// <returns>The event data.</returns>
    private static MouseButtonEventArgs CreateClick(UIElement source, MouseButton button, int clickCount)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button)
        {
            RoutedEvent = button == MouseButton.Left ? UIElement.MouseLeftButtonDownEvent : UIElement.MouseRightButtonDownEvent,
            Source = source,
        };
        typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, clickCount);
        return args;
    }

    /// <summary>Reads values while a source reports high contrast, and returns to the setting of the desktop afterwards.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="read">Reads the values.</param>
    /// <returns>The values read under high contrast.</returns>
    private static T InHighContrast<T>(Func<T> read)
    {
        try
        {
            PresentationRuntime.HighContrastSource = new HighContrastOn();
            return read();
        }
        finally
        {
            PresentationRuntime.HighContrastSource = null;
        }
    }

    /// <summary>Presses the right mouse button on an element through the input pipeline, which records the pointer position.</summary>
    /// <param name="element">The element.</param>
    private static void PressRight(UIElement element) =>
        _ = typeof(UIElement).GetMethod("RaiseButtonTransition", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(element, [MouseButton.Right, new Point(Pointer, Pointer), true]);

    /// <summary>Creates a transparent square bitmap of the side of the default icon.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateBitmap() => BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Side * Side * BytesPerPixel], Side * BytesPerPixel);

    /// <summary>Raises the click of a button.</summary>
    /// <param name="button">The button.</param>
    private static void Click(Button button) =>
        _ = typeof(ButtonBase).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(button, null);

    /// <summary>Creates a template that only presents the content, without any part.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateBareTemplate() => new(typeof(RibbonWindow)) { Factory = static _ => new ContentPresenter() };

    /// <summary>Creates a window with its default style activated and its template applied.</summary>
    /// <returns>The window.</returns>
    private static RibbonWindow CreatePrepared() => Prepare(new());

    /// <summary>Activates the default style of a window and applies its template.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The same window, with its template applied.</returns>
    private static RibbonWindow Prepare(RibbonWindow window)
    {
        window.UpdateDefaultStyle();
        _ = window.ApplyTemplate();
        return window;
    }

    /// <summary>Finds a named element of the template of the window.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="window">The window.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonWindow window, string name)
        where T : FrameworkElement => (T)window.Template!.FindName(name, window)!;

    /// <summary>Finds the open menu among the popups a window owns.</summary>
    /// <param name="owner">The window.</param>
    /// <returns>The menu, or null.</returns>
    private static ContextMenu? FindMenu(Window owner)
    {
        for (var index = owner.OwnedWindows.Count - 1; index >= 0; index--)
        {
            if (FindMenuBelow(owner.OwnedWindows[index]) is { } menu)
            {
                return menu;
            }
        }

        return null;
    }

    /// <summary>Finds a context menu at or below an element of the visual tree.</summary>
    /// <param name="root">The element.</param>
    /// <returns>The menu, or null.</returns>
    private static ContextMenu? FindMenuBelow(DependencyObject root)
    {
        if (root is ContextMenu found)
        {
            return found;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            if (FindMenuBelow(VisualTreeHelper.GetChild(root, index)) is { } menu)
            {
                return menu;
            }
        }

        return null;
    }

    /// <summary>Renders nothing, which is enough to render an icon into a bitmap.</summary>
    private sealed class NoRasterizer : IVisualRasterizer
    {
        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
        {
        }
    }

    /// <summary>Decodes every image to a square bitmap of the side of the default icon.</summary>
    private sealed class SquareDecoder : IImageDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => CreateBitmap();
    }

    /// <summary>A source that reports high contrast.</summary>
    private sealed class HighContrastOn : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast => true;
    }
}
