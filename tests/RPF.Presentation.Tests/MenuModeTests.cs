// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies menu mode: focus capture and restore, Alt and F10 for a main menu, and hover opening.</summary>
[NotInParallel]
public sealed class MenuModeTests
{
    /// <summary>The available menu width.</summary>
    private const double SurfaceWidth = 500;

    /// <summary>The available menu height.</summary>
    private const double SurfaceHeight = 100;

    /// <summary>The width of the menu items arranged for pointer input.</summary>
    private const double ItemWidth = 60;

    /// <summary>The point inside an arranged item.</summary>
    private const double PointerInset = 5;

    /// <summary>The UI scenario deadline in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the previously registered text measurement provider.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Verifies focusing an item enters menu mode and Escape leaves it and restores the focus from before.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EscapeLeavesMenuModeAndRestoresThePreviousFocus()
    {
        var outside = new Border { Focusable = true };
        var menu = new Menu();
        var file = new MenuItem { Header = "File" };
        _ = menu.Items.Add(file);
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        _ = outside.Focus();

        _ = file.Focus();
        var entered = IsMenuMode(menu);
        file.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = file });

        await Assert.That(entered).IsTrue();
        await Assert.That(IsMenuMode(menu)).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(outside);
    }

    /// <summary>Verifies choosing a top-level item leaves menu mode and restores the focus from before.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ChoosingATopLevelItemRestoresThePreviousFocus()
    {
        var outside = new Border { Focusable = true };
        var menu = new Menu();
        var clicks = 0;
        var exit = new MenuItem { Header = "Exit" };
        exit.Click += (_, _) => clicks++;
        _ = menu.Items.Add(exit);
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        _ = outside.Focus();
        _ = exit.Focus();

        exit.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent, Source = exit });

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(IsMenuMode(menu)).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(outside);
    }

    /// <summary>Verifies choosing a leaf of a submenu closes the menu and restores the focus from before.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ChoosingASubmenuLeafClosesTheMenuAndRestoresThePreviousFocus()
    {
        var result = await OnUiThread(static () =>
        {
            var (window, menu, file, leaf, outside) = CreateWindowWithMenu();
            _ = outside.Focus();
            file.RaiseEvent(new KeyEventArgs(Key.Down) { RoutedEvent = Keyboard.KeyDownEvent, Source = file });
            var open = file.IsSubmenuOpen && IsMenuMode(menu) && ReferenceEquals(Keyboard.FocusedElement, leaf);

            leaf.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent, Source = leaf });

            var result = (open, Closed: !file.IsSubmenuOpen, Mode: IsMenuMode(menu), Restored: ReferenceEquals(Keyboard.FocusedElement, outside));
            window.Close();
            return result;
        });

        await Assert.That(result.open).IsTrue();
        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.Mode).IsFalse();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>Verifies the first Escape closes the submenu, and the second leaves menu mode and restores the focus from before.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EscapeClosesTheSubmenuThenLeavesMenuMode()
    {
        var result = await OnUiThread(static () =>
        {
            var (window, menu, file, leaf, outside) = CreateWindowWithMenu();
            _ = outside.Focus();
            file.RaiseEvent(new KeyEventArgs(Key.Down) { RoutedEvent = Keyboard.KeyDownEvent, Source = file });
            leaf.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = leaf });
            var afterFirst = (Closed: !file.IsSubmenuOpen, Mode: IsMenuMode(menu), OnHeader: ReferenceEquals(Keyboard.FocusedElement, file));

            file.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = file });

            var result = (afterFirst, Mode: IsMenuMode(menu), Restored: ReferenceEquals(Keyboard.FocusedElement, outside));
            window.Close();
            return result;
        });

        await Assert.That(result.afterFirst.Closed).IsTrue();
        await Assert.That(result.afterFirst.Mode).IsTrue();
        await Assert.That(result.afterFirst.OnHeader).IsTrue();
        await Assert.That(result.Mode).IsFalse();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>Verifies a pointer press outside the menu closes it, leaves menu mode and restores the focus from before.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClickingOutsideClosesTheMenuAndLeavesMenuMode()
    {
        var result = await OnUiThread(static () =>
        {
            var (window, menu, file, _, outside) = CreateWindowWithMenu();
            _ = outside.Focus();
            file.RaiseEvent(new KeyEventArgs(Key.Down) { RoutedEvent = Keyboard.KeyDownEvent, Source = file });

            PopupPresentationRuntime.NotifyPointerPressed(window, new(1, 1));

            var result = (Closed: !file.IsSubmenuOpen, Mode: IsMenuMode(menu), Restored: ReferenceEquals(Keyboard.FocusedElement, outside));
            window.Close();
            return result;
        });

        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.Mode).IsFalse();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>Verifies moving the focus out of the menu leaves menu mode without taking the focus back.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FocusMovedOutOfTheMenuLeavesMenuMode()
    {
        var elsewhere = new Border { Focusable = true };
        var menu = new Menu();
        var file = new MenuItem { Header = "File" };
        _ = menu.Items.Add(file);
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        _ = file.Focus();

        _ = elsewhere.Focus();

        await Assert.That(IsMenuMode(menu)).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(elsewhere);
    }

    /// <summary>Verifies Alt focuses the first enabled item of the main menu and Escape leaves it again.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AltFocusesTheMainMenuAndEscapeLeavesIt()
    {
        var outside = new Border { Focusable = true };
        var (menu, _, edit) = CreateDisabledFirstMenu();
        _ = outside.Focus();

        PressAndRelease(outside, Key.LeftAlt);

        await Assert.That(IsMenuMode(menu)).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(edit);

        edit.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = edit });

        await Assert.That(IsMenuMode(menu)).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(outside);
    }

    /// <summary>Verifies F10 focuses the main menu, and F10 or Alt leave it again.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task F10FocusesTheMainMenuAndAltLeavesIt()
    {
        var outside = new Border { Focusable = true };
        var menu = new Menu();
        var file = new MenuItem { Header = "File" };
        _ = menu.Items.Add(file);
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        _ = outside.Focus();

        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.F10) { RoutedEvent = Keyboard.KeyDownEvent, Source = outside });
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.F10) { RoutedEvent = Keyboard.KeyUpEvent, Source = outside });

        await Assert.That(IsMenuMode(menu)).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(file);

        PressAndRelease(file, Key.LeftAlt);

        await Assert.That(IsMenuMode(menu)).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(outside);
    }

    /// <summary>Verifies Alt used together with another key, or on a menu that is not the main menu, does not enter menu mode.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AltDoesNotEnterMenuModeWithAnotherKeyOrOnANonMainMenu()
    {
        var outside = new Border { Focusable = true };
        var menu = new Menu();
        _ = menu.Items.Add(new MenuItem { Header = "File" });
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        _ = outside.Focus();

        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.LeftAlt) { RoutedEvent = Keyboard.KeyDownEvent, Source = outside });
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.F) { RoutedEvent = Keyboard.KeyDownEvent, Source = outside });
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.F) { RoutedEvent = Keyboard.KeyUpEvent, Source = outside });
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.LeftAlt) { RoutedEvent = Keyboard.KeyUpEvent, Source = outside });
        var withKey = IsMenuMode(menu);
        menu.IsMainMenu = false;
        PressAndRelease(outside, Key.LeftAlt);

        await Assert.That(withKey).IsFalse();
        await Assert.That(IsMenuMode(menu)).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(outside);
    }

    /// <summary>Verifies a top-level header opens on hover only while the menu is in menu mode that was entered with the mouse.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TopLevelHeaderOpensOnHoverOnlyInMouseMenuMode()
    {
        var result = await OnUiThread(static () =>
        {
            var (window, menu, file, edit) = CreateTwoHeaderMenu();
            edit.DispatchPointerEntered(new(PointerInset, PointerInset));
            var notInMenuMode = edit.IsSubmenuOpen;
            edit.DispatchPointerExited(new(PointerInset, PointerInset));

            file.DispatchPointerPressed(new(PointerInset, PointerInset));
            file.DispatchPointerReleased(new(PointerInset, PointerInset));
            var clicked = (Open: file.IsSubmenuOpen, Mode: IsMenuMode(menu));
            file.IsSubmenuOpen = false;
            var afterClose = IsMenuMode(menu);
            var open = OpenOnMouseEnter(menu);
            edit.DispatchPointerEntered(new(PointerInset, PointerInset));
            var inMenuMode = edit.IsSubmenuOpen;
            window.Close();
            return (notInMenuMode, clicked, inMenuMode, afterClose, open);
        });

        await Assert.That(result.notInMenuMode).IsFalse();
        await Assert.That(result.clicked.Open).IsTrue();
        await Assert.That(result.clicked.Mode).IsTrue();
        await Assert.That(result.afterClose).IsTrue();
        await Assert.That(result.open).IsTrue();
        await Assert.That(result.inMenuMode).IsTrue();
    }

    /// <summary>Verifies a top-level header does not open on hover after the menu was entered with the keyboard, or after it was left.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TopLevelHeaderDoesNotOpenOnHoverInKeyboardMenuModeOrAfterLeavingIt()
    {
        var result = await OnUiThread(static () =>
        {
            var (window, menu, file, edit) = CreateTwoHeaderMenu();
            PressAndRelease(window, Key.LeftAlt);
            var keyboardMode = IsMenuMode(menu);
            edit.DispatchPointerEntered(new(PointerInset, PointerInset));
            var duringKeyboardMode = edit.IsSubmenuOpen;
            edit.DispatchPointerExited(new(PointerInset, PointerInset));

            file.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = file });
            edit.DispatchPointerEntered(new(PointerInset, PointerInset));
            var afterLeaving = edit.IsSubmenuOpen;
            window.Close();
            return (keyboardMode, duringKeyboardMode, afterLeaving);
        });

        await Assert.That(result.keyboardMode).IsTrue();
        await Assert.That(result.duringKeyboardMode).IsFalse();
        await Assert.That(result.afterLeaving).IsFalse();
    }

    /// <summary>Reads the internal menu mode flag of a menu.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>Whether the menu is in menu mode.</returns>
    private static bool IsMenuMode(MenuBase menu) =>
        (bool)typeof(MenuBase).GetProperty(nameof(IsMenuMode), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(menu)!;

    /// <summary>Reads the internal flag that makes the top-level items open on mouse enter.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>Whether the items open on mouse enter.</returns>
    private static bool OpenOnMouseEnter(MenuBase menu) =>
        (bool)typeof(MenuBase).GetProperty(nameof(OpenOnMouseEnter), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(menu)!;

    /// <summary>Raises the key down and key up of a key through the input pipeline.</summary>
    /// <param name="source">The element that has the focus.</param>
    /// <param name="key">The key.</param>
    private static void PressAndRelease(UIElement source, Key key)
    {
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = source });
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyUpEvent, Source = source });
    }

    /// <summary>Creates a menu whose first item is disabled and which has a separator before the item that takes the focus.</summary>
    /// <returns>The menu, its disabled item and its first enabled item.</returns>
    private static (Menu Menu, MenuItem Disabled, MenuItem Enabled) CreateDisabledFirstMenu()
    {
        var menu = new Menu();
        var disabled = new MenuItem { Header = "Disabled", IsEnabled = false };
        var enabled = new MenuItem { Header = "Edit" };
        _ = menu.Items.Add(disabled);
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(enabled);
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        return (menu, disabled, enabled);
    }

    /// <summary>Creates a window with a focusable element and a menu with one header that has one leaf.</summary>
    /// <returns>The window, the menu, the header, the leaf and the focusable element.</returns>
    private static (Window Window, Menu Menu, MenuItem File, MenuItem Leaf, Border Outside) CreateWindowWithMenu()
    {
        var menu = new Menu();
        var file = new MenuItem { Header = "File" };
        var leaf = new MenuItem { Header = "Open" };
        _ = file.Items.Add(leaf);
        _ = menu.Items.Add(file);
        var outside = new Border { Focusable = true, Height = SurfaceHeight };
        var panel = new StackPanel();
        _ = panel.Children.Add(menu);
        _ = panel.Children.Add(outside);
        var window = new Window { Content = panel };
        window.Show();
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        menu.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
        return (window, menu, file, leaf, outside);
    }

    /// <summary>Creates a window with a menu of two headers, arranged side by side.</summary>
    /// <returns>The window, the menu and the two headers.</returns>
    private static (Window Window, Menu Menu, MenuItem File, MenuItem Edit) CreateTwoHeaderMenu()
    {
        var menu = new Menu();
        var file = new MenuItem { Header = "File", Width = ItemWidth };
        var edit = new MenuItem { Header = "Edit", Width = ItemWidth };
        _ = file.Items.Add(new MenuItem { Header = "Open" });
        _ = edit.Items.Add(new MenuItem { Header = "Copy" });
        _ = menu.Items.Add(file);
        _ = menu.Items.Add(edit);
        var window = new Window { Content = menu };
        window.Show();
        menu.Measure(new(SurfaceWidth, SurfaceHeight));
        menu.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
        return (window, menu, file, edit);
    }

    /// <summary>Runs a scenario on a thread of its own with a test presentation host.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The result of the scenario.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var field = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var application = field.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                field.SetValue(null, null);
                PresentationRuntime.HostFactory = new PopupTests.TestHostFactory();
                completion.SetResult(scenario());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            field.SetValue(null, application);
        }
    }

    /// <summary>Supplies fixed text dimensions.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
