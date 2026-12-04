// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;

namespace RPF.Platform.Tests;

/// <summary>Verifies that every native mouse button reaches the elements as the matching WPF mouse events.</summary>
[NotInParallel]
public sealed partial class NativeHostMouseButtonTests
{
    /// <summary>The ordered native pointer-press packet kind.</summary>
    private const int PressKind = 4;

    /// <summary>The ordered native pointer-release packet kind.</summary>
    private const int ReleaseKind = 5;

    /// <summary>The host identity of the left button.</summary>
    private const uint LeftButton = 1;

    /// <summary>The host identity of the right button.</summary>
    private const uint RightButton = 2;

    /// <summary>The host identity of the middle button.</summary>
    private const uint MiddleButton = 3;

    /// <summary>The host identity of the first extra button.</summary>
    private const uint XButton1 = 4;

    /// <summary>The host identity of the second extra button.</summary>
    private const uint XButton2 = 5;

    /// <summary>A host identity no mouse button has.</summary>
    private const uint UnknownButton = 9;

    /// <summary>The arranged test window and control extent.</summary>
    private const float Extent = 40;

    /// <summary>The pointer coordinate inside the content.</summary>
    private const float Inside = 10;

    /// <summary>A pointer coordinate too far from the others for a press to continue their click count.</summary>
    private const float Apart = 30;

    /// <summary>The expected click count of a second quick press.</summary>
    private const int SecondClick = 2;

    /// <summary>Caches a typed open delegate to the actual host entry point before dispatching any packets.</summary>
    private static readonly Action<PlatformWpfWindow, NativePointerEvent> DispatchPointer = typeof(PlatformWpfWindow)
        .GetMethod(nameof(DispatchPointer), BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<PlatformWpfWindow, NativePointerEvent>>();

    /// <summary>Caches the thread-local dispatcher override used only around synchronous scenarios.</summary>
    private static readonly FieldInfo CurrentDispatcherField = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>A right press and release raise the tunneling and bubbling events in WPF order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightButtonRaisesEventsInWpfOrder()
    {
        var log = new List<string>();
        var states = new List<MouseButtonState>();
        WithHost(
            static () => new Border { Background = Brushes.White },
            (host, content) =>
            {
                Record(content, log);
                Send(host, PressKind, RightButton);
                states.Add(Mouse.RightButton);
                Send(host, ReleaseKind, RightButton);
                states.Add(Mouse.RightButton);
            });

        await Assert.That(log).IsEquivalentTo(
            [
                "PreviewMouseDown Right Pressed",
                "PreviewMouseRightButtonDown Right Pressed",
                "MouseDown Right Pressed",
                "MouseRightButtonDown Right Pressed",
                "PreviewMouseUp Right Released",
                "PreviewMouseRightButtonUp Right Released",
                "MouseUp Right Released",
                "MouseRightButtonUp Right Released",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(states).IsEquivalentTo([MouseButtonState.Pressed, MouseButtonState.Released], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Middle and extra buttons raise only the general events and are reported by the mouse device.</summary>
    /// <param name="button">The host button identity.</param>
    /// <param name="expected">The expected changed button.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(MiddleButton, MouseButton.Middle)]
    [Arguments(XButton1, MouseButton.XButton1)]
    [Arguments(XButton2, MouseButton.XButton2)]
    public async Task OtherButtonsRaiseOnlyTheGeneralEvents(uint button, MouseButton expected)
    {
        var log = new List<string>();
        var states = new List<MouseButtonState>();
        WithHost(
            static () => new Border { Background = Brushes.White },
            (host, content) =>
            {
                Record(content, log);
                Send(host, PressKind, button);
                states.Add(StateOf(expected));
                Send(host, ReleaseKind, button);
                states.Add(StateOf(expected));
            });

        await Assert.That(log).IsEquivalentTo(
            [
                $"PreviewMouseDown {expected} Pressed",
                $"MouseDown {expected} Pressed",
                $"PreviewMouseUp {expected} Released",
                $"MouseUp {expected} Released",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(states).IsEquivalentTo([MouseButtonState.Pressed, MouseButtonState.Released], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Each event reports every button that is held when it is raised.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsReportEveryHeldButton()
    {
        var seen = new List<string>();
        WithHost(
            static () => new Border { Background = Brushes.White },
            (host, content) =>
            {
                content.MouseDown += (_, e) => seen.Add($"down {e.ChangedButton} L={e.LeftButton} R={e.RightButton} M={e.MiddleButton} X1={e.XButton1}");
                content.MouseUp += (_, e) => seen.Add($"up {e.ChangedButton} L={e.LeftButton} R={e.RightButton} M={e.MiddleButton} X1={e.XButton1}");
                Send(host, PressKind, LeftButton);
                Send(host, PressKind, RightButton);
                Send(host, PressKind, XButton1);
                Send(host, ReleaseKind, RightButton);
                Send(host, ReleaseKind, LeftButton);
                Send(host, ReleaseKind, XButton1);
            });

        await Assert.That(seen).IsEquivalentTo(
            [
                "down Left L=Pressed R=Released M=Released X1=Released",
                "down Right L=Pressed R=Pressed M=Released X1=Released",
                "down XButton1 L=Pressed R=Pressed M=Released X1=Pressed",
                "up Right L=Pressed R=Released M=Released X1=Pressed",
                "up Left L=Released R=Released M=Released X1=Pressed",
                "up XButton1 L=Released R=Released M=Released X1=Released",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A second quick press of the same button counts as a double click and another button starts over.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClickCountsFollowTheButton()
    {
        var counts = new List<int>();
        WithHost(
            static () => new Border { Background = Brushes.White },
            (host, content) =>
            {
                content.MouseDown += (_, e) => counts.Add(e.ClickCount);
                Send(host, PressKind, RightButton, Apart);
                Send(host, ReleaseKind, RightButton, Apart);
                Send(host, PressKind, RightButton, Apart);
                Send(host, ReleaseKind, RightButton, Apart);
                Send(host, PressKind, MiddleButton, Apart);
                Send(host, ReleaseKind, MiddleButton, Apart);
            });

        await Assert.That(counts).IsEquivalentTo([1, SecondClick, 1], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A right press does not click, press, focus or capture a button and does not disturb a held left press.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightPressDoesNotActivateOrFocus()
    {
        var clicks = 0;
        var pressedWhileRight = false;
        var focusedAfterRight = true;
        var capturedAfterRight = true;
        var pressedAfterRelease = true;
        WithHost(
            static () => new Button { ClickMode = ClickMode.Release, Content = new Border { Width = Extent, Height = Extent, Focusable = false } },
            (host, content) =>
            {
                var button = (Button)content;
                button.Click += (_, _) => clicks++;
                Send(host, PressKind, RightButton);
                pressedWhileRight = button.IsPressed;
                focusedAfterRight = button.IsKeyboardFocused;
                capturedAfterRight = button.IsMouseCaptured;
                Send(host, ReleaseKind, RightButton);
                Send(host, PressKind, LeftButton);
                Send(host, PressKind, RightButton);
                Send(host, ReleaseKind, RightButton);
                Send(host, ReleaseKind, LeftButton);
                pressedAfterRelease = button.IsPressed;
            });

        await Assert.That(pressedWhileRight).IsFalse();
        await Assert.That(focusedAfterRight).IsFalse();
        await Assert.That(capturedAfterRight).IsFalse();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(pressedAfterRelease).IsFalse();
    }

    /// <summary>A button identity that no mouse button has is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownButtonIsIgnored()
    {
        var count = 0;
        WithHost(
            static () => new Border { Background = Brushes.White },
            (host, content) =>
            {
                content.MouseDown += (_, _) => count++;
                content.MouseUp += (_, _) => count++;
                Send(host, PressKind, UnknownButton);
                Send(host, ReleaseKind, UnknownButton);
            });

        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Gets the state of one mouse button from the primary device.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The state.</returns>
    private static MouseButtonState StateOf(MouseButton button) => button switch
    {
        MouseButton.Middle => Mouse.MiddleButton,
        MouseButton.XButton1 => Mouse.XButton1,
        MouseButton.XButton2 => Mouse.XButton2,
        MouseButton.Right => Mouse.RightButton,
        _ => Mouse.LeftButton,
    };

    /// <summary>Logs the mouse button events of an element in routing order.</summary>
    /// <param name="content">The element.</param>
    /// <param name="log">The log.</param>
    private static void Record(UIElement content, List<string> log)
    {
        content.PreviewMouseDown += (_, e) => log.Add($"PreviewMouseDown {e.ChangedButton} {e.ButtonState}");
        content.PreviewMouseRightButtonDown += (_, e) => log.Add($"PreviewMouseRightButtonDown {e.ChangedButton} {e.ButtonState}");
        content.MouseDown += (_, e) => log.Add($"MouseDown {e.ChangedButton} {e.ButtonState}");
        content.MouseRightButtonDown += (_, e) => log.Add($"MouseRightButtonDown {e.ChangedButton} {e.ButtonState}");
        content.PreviewMouseUp += (_, e) => log.Add($"PreviewMouseUp {e.ChangedButton} {e.ButtonState}");
        content.PreviewMouseRightButtonUp += (_, e) => log.Add($"PreviewMouseRightButtonUp {e.ChangedButton} {e.ButtonState}");
        content.MouseUp += (_, e) => log.Add($"MouseUp {e.ChangedButton} {e.ButtonState}");
        content.MouseRightButtonUp += (_, e) => log.Add($"MouseRightButtonUp {e.ChangedButton} {e.ButtonState}");
    }

    /// <summary>Delivers a button packet at the interior point through the production host entry.</summary>
    /// <param name="host">The synthetic host.</param>
    /// <param name="kind">The press or release kind.</param>
    /// <param name="button">The host button identity.</param>
    /// <param name="at">The pointer coordinate on both axes.</param>
    private static void Send(NativeHostButtonDispatchTests.ManagedHostScope host, int kind, uint button, float at = Inside) =>
        DispatchPointer(host.Host, new() { Kind = kind, X = at, Y = at, Button = button });

    /// <summary>Runs a scenario against a synthetic active host on a thread of its own.</summary>
    /// <param name="create">Creates the window content.</param>
    /// <param name="scenario">The scenario.</param>
    private static void WithHost(Func<UIElement> create, Action<NativeHostButtonDispatchTests.ManagedHostScope, UIElement> scenario)
    {
        // The mouse device belongs to the thread. A test of another class that ran on this thread with a native capture provider leaves the device
        // refusing the capture of an element without such a provider, as WPF does, so the scenario starts with the device of a new thread.
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                RunWithHost(create, scenario);
            }
            catch (Exception exception)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    /// <summary>Runs a scenario against a synthetic active host with a private dispatcher and releases every mouse button afterwards.</summary>
    /// <param name="create">Creates the window content.</param>
    /// <param name="scenario">The scenario.</param>
    private static void RunWithHost(Func<UIElement> create, Action<NativeHostButtonDispatchTests.ManagedHostScope, UIElement> scenario)
    {
        // The click count continues the last press of the thread, which an earlier test of any class may have made a moment ago.
        _ = typeof(Mouse).Assembly.GetType("System.Windows.Input.MouseClickTracker")!
            .GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, null);
        var previous = Dispatcher.CurrentDispatcher;
        var dispatcher = new Dispatcher();
        CurrentDispatcherField.SetValue(null, dispatcher);
        try
        {
            var content = create();
            var window = new Window { Width = Extent, Height = Extent, Content = content, Visibility = Visibility.Visible };
            window.Measure(new(Extent, Extent));
            window.Arrange(new(0, 0, Extent, Extent));
            using var host = new NativeHostButtonDispatchTests.ManagedHostScope(new(window, InertWindowBackend.Instance), true);
            scenario(host, content);
        }
        finally
        {
            try
            {
                _ = Keyboard.Focus(null);
            }
            finally
            {
                dispatcher.InvokeShutdown();
                CurrentDispatcherField.SetValue(null, previous);
            }
        }
    }
}
