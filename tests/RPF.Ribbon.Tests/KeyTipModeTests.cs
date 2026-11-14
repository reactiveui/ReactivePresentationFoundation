// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>
/// Tests key tip mode: the keys that enter and leave it, the key tips it shows, and the text that is matched against them. The input
/// is staged through the input manager, as a host stages it; the stage of the mode is read from the service by reflection.
/// </summary>
[NotInParallel]
public sealed class KeyTipModeTests
{
    /// <summary>The stage of the service outside key tip mode.</summary>
    private const string None = "None";

    /// <summary>The stage of the service between the key that enters key tip mode and the key tips showing.</summary>
    private const string Pending = "Pending";

    /// <summary>The stage of the service while key tips are showing.</summary>
    private const string Enabled = "Enabled";

    /// <summary>The key tip of the first element.</summary>
    private const string First = "a";

    /// <summary>The key tip of the second element, which starts like the third.</summary>
    private const string Second = "bc";

    /// <summary>The key tip of the third element, which starts like the second.</summary>
    private const string Third = "bd";

    /// <summary>The key tips of the three elements as they show: in capitals.</summary>
    private const string AllShown = "A,BC,BD";

    /// <summary>The key tips that start like the second as they show.</summary>
    private const string StartShown = "BC,BD";

    /// <summary>The longest time to wait for the key tips that show by themselves while Alt is held.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);

    /// <summary>A place over an element for the mouse pointer.</summary>
    private static readonly Point Pointer = new(1, 1);

    /// <summary>Verifies Alt prepares key tip mode when it goes down and shows the key tips of the window when it goes up.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AltShowsTheKeyTipsWhenItIsReleased()
    {
        var (downHandled, afterDown, afterUp) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var handled = scene.Press(Key.LeftAlt, ModifierKeys.Alt);
            var down = (KeyTipScene.State, scene.ShownKeyTips);
            _ = scene.Release(Key.LeftAlt);
            return (handled, down, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(downHandled).IsTrue();
        await Assert.That(afterDown).IsEqualTo((Pending, string.Empty));
        await Assert.That(afterUp).IsEqualTo((Enabled, AllShown));
    }

    /// <summary>Verifies the key tips show by themselves while Alt is held, and stay when Alt is released after that.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipsShowAfterAMomentWhileAltIsHeld()
    {
        var (whileHeld, afterUp) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            _ = scene.Press(Key.LeftAlt, ModifierKeys.Alt);
            var started = Stopwatch.GetTimestamp();
            while (KeyTipScene.State == Pending && Stopwatch.GetElapsedTime(started) < LongestWait)
            {
                KeyTipScene.Pump();
                _ = Thread.Yield();
            }

            var held = (KeyTipScene.State, scene.ShownKeyTips);
            _ = scene.Release(Key.LeftAlt);
            return (held, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(whileHeld).IsEqualTo((Enabled, AllShown));
        await Assert.That(afterUp).IsEqualTo((Enabled, AllShown));
    }

    /// <summary>Verifies F10 prepares key tip mode when it goes down and shows the key tips when it goes up.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task F10ShowsTheKeyTipsWhenItIsReleased()
    {
        var (downHandled, afterDown, afterUp) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var handled = scene.Press(Key.F10);
            var down = KeyTipScene.State;
            _ = scene.Release(Key.F10);
            return (handled, down, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(downHandled).IsTrue();
        await Assert.That(afterDown).IsEqualTo(Pending);
        await Assert.That(afterUp).IsEqualTo((Enabled, AllShown));
    }

    /// <summary>Verifies Alt and F10 with Shift or Control held, and Alt in a window without key tips, do not enter key tip mode.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeysThatAreNoKeyTipKeysDoNotEnterTheMode()
    {
        var (anyHandled, state) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            using var empty = new KeyTipScene(KeyTipScene.CreateTarget(null));
            var shifted = scene.Press(Key.LeftAlt, ModifierKeys.Alt | ModifierKeys.Shift);
            var controlled = scene.Press(Key.F10, ModifierKeys.Control);
            var letter = scene.Press(Key.A);
            var withoutKeyTips = empty.Press(Key.LeftAlt, ModifierKeys.Alt);
            var entered = KeyTipScene.State;
            _ = scene.Release(Key.LeftAlt);
            return (shifted || controlled || letter || withoutKeyTips, entered);
        });

        await Assert.That(anyHandled).IsFalse();
        await Assert.That(state).IsEqualTo(None);
    }

    /// <summary>
    /// Verifies a key tip that is typed completely raises the tunneling and then the bubbling access event on its element, without
    /// regard to case, and that key tip mode is left afterwards.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TypingAKeyTipAccessesItsElementAndLeavesTheMode()
    {
        var (handled, raised, after) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var first = scene.Panel.Children[0];
            List<string> events = [];
            KeyTipAccessedEventHandler record = (_, e) => events.Add($"{e.RoutedEvent.Name}:{ReferenceEquals(e.OriginalSource, first)}:{KeyTipScene.State}");
            KeyTipService.AddPreviewKeyTipAccessedHandler(scene.Window, record);
            KeyTipService.AddKeyTipAccessedHandler(scene.Window, record);
            scene.TapAlt();
            var typed = scene.Type(First.ToUpperInvariant());
            return (typed, string.Join(' ', events), (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(handled).IsTrue();
        await Assert.That(raised).IsEqualTo("PreviewKeyTipAccessed:True:Enabled KeyTipAccessed:True:Enabled");
        await Assert.That(after).IsEqualTo((None, string.Empty));
    }

    /// <summary>Verifies text that is typed while Alt is still held shows the key tips at once and is matched against them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TypingWhileAltIsHeldMatchesAtOnce()
    {
        var (handled, accessed, state) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var count = 0;
            KeyTipService.AddKeyTipAccessedHandler(scene.Panel.Children[0], (_, _) => count++);
            _ = scene.Press(Key.LeftAlt, ModifierKeys.Alt);
            var typed = scene.Type(First);
            return (typed, count, KeyTipScene.State);
        });

        await Assert.That(handled).IsTrue();
        await Assert.That(accessed).IsEqualTo(1);
        await Assert.That(state).IsEqualTo(None);
    }

    /// <summary>
    /// Verifies text that starts some key tips hides the others and waits for more text, that text that starts none changes nothing,
    /// and that a space is not text for key tips.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TypingTheStartOfKeyTipsHidesTheOthers()
    {
        var (handled, afterStart, afterStranger, afterRest) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var accessed = string.Empty;
            KeyTipService.AddKeyTipAccessedHandler(scene.Window, (_, e) => accessed += KeyTipService.GetKeyTip((DependencyObject)e.OriginalSource));
            scene.TapAlt();
            var space = scene.Type(" ");
            var start = scene.Type(Second[..1]);
            var started = (KeyTipScene.State, scene.ShownKeyTips);
            var stranger = scene.Type("x");
            var refused = (KeyTipScene.State, scene.ShownKeyTips, accessed);
            _ = scene.Type(Third[1..]);
            return ((space, start, stranger), started, refused, (KeyTipScene.State, scene.ShownKeyTips, accessed));
        });

        await Assert.That(handled).IsEqualTo((false, true, true));
        await Assert.That(afterStart).IsEqualTo((Enabled, StartShown));
        await Assert.That(afterStranger).IsEqualTo((Enabled, StartShown, string.Empty));
        await Assert.That(afterRest).IsEqualTo((None, string.Empty, Third));
    }

    /// <summary>
    /// Verifies the key tip of a disabled element shows disabled and is not accessed, and that an element that is not visible shows
    /// no key tip.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledAndInvisibleElementsAreNotAccessed()
    {
        var (shown, keyTipIsEnabled, after) = await KeyTipScene.Run(static () =>
        {
            var disabled = KeyTipScene.CreateTarget(First);
            disabled.IsEnabled = false;
            var collapsed = KeyTipScene.CreateTarget(Second);
            collapsed.Visibility = Visibility.Collapsed;
            using var scene = new KeyTipScene(disabled, collapsed, KeyTipScene.CreateTarget(Third));
            var accessed = 0;
            KeyTipService.AddKeyTipAccessedHandler(scene.Window, (_, _) => accessed++);
            scene.TapAlt();
            var keyTips = scene.ShownKeyTips;
            var isEnabled = scene.FindKeyTip(disabled)!.IsEnabled;
            _ = scene.Type(First);
            _ = scene.Type(Second);
            return (keyTips, isEnabled, (KeyTipScene.State, scene.ShownKeyTips, accessed));
        });

        await Assert.That(shown).IsEqualTo("A,BD");
        await Assert.That(keyTipIsEnabled).IsFalse();
        await Assert.That(after).IsEqualTo((Enabled, "A,BD", 0));
    }

    /// <summary>Verifies a key that moves the focus or activates what has it leaves key tip mode.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(Key.Tab)]
    [Arguments(Key.Enter)]
    [Arguments(Key.Space)]
    [Arguments(Key.Left)]
    [Arguments(Key.Down)]
    [Arguments(Key.PageUp)]
    [Arguments(Key.End)]
    public async Task ClosingKeysLeaveTheMode(Key key)
    {
        var (before, after) = await KeyTipScene.Run(() =>
        {
            using var scene = CreateScene();
            scene.TapAlt();
            var state = KeyTipScene.State;
            _ = scene.Press(key);
            return (state, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(before).IsEqualTo(Enabled);
        await Assert.That(after).IsEqualTo((None, string.Empty));
    }

    /// <summary>
    /// Verifies Shift and the digits of the number pad leave key tip mode while Alt is held, where they are system keys, and that a
    /// letter does not.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SystemClosingKeysLeaveTheModeWhileAltIsHeld()
    {
        var (afterLetter, afterDigit) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            _ = scene.Press(Key.LeftAlt, ModifierKeys.Alt);
            _ = scene.Type(Second[..1]);
            _ = scene.Press(Key.B, ModifierKeys.Alt);
            var letter = KeyTipScene.State;
            _ = scene.Press(Key.NumPad1, ModifierKeys.Alt);
            return (letter, KeyTipScene.State);
        });

        await Assert.That(afterLetter).IsEqualTo(Enabled);
        await Assert.That(afterDigit).IsEqualTo(None);
    }

    /// <summary>Verifies a second tap of Alt leaves key tip mode and handles the release of the key.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ASecondTapOfAltLeavesTheMode()
    {
        var (afterDown, upHandled, afterUp) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            scene.TapAlt();
            _ = scene.Press(Key.LeftAlt, ModifierKeys.Alt);
            var down = KeyTipScene.State;
            var handled = scene.Release(Key.LeftAlt);
            return (down, handled, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(afterDown).IsEqualTo(Enabled);
        await Assert.That(upHandled).IsTrue();
        await Assert.That(afterUp).IsEqualTo((None, string.Empty));
    }

    /// <summary>
    /// Verifies a mouse button that goes down leaves key tip mode, and that the wheel is swallowed while the key tips show. The mouse
    /// input comes from the element as a host reports it.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheMouseLeavesTheModeAndTheWheelIsSwallowed()
    {
        var (afterWheel, afterPress, wheelHandled) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var first = scene.Panel.Children[0];
            List<bool> handled = [];
            first.AddHandler(Mouse.MouseWheelEvent, new MouseWheelEventHandler((_, e) => handled.Add(e.Handled)), true);
            scene.TapAlt();
            first.DispatchMouseWheel(Pointer, 1);
            var wheel = KeyTipScene.State;
            first.DispatchPointerPressed(Pointer);
            var press = (KeyTipScene.State, scene.ShownKeyTips);
            first.DispatchPointerReleased(Pointer);
            first.DispatchMouseWheel(Pointer, 1);
            return (wheel, press, string.Join(',', handled));
        });

        await Assert.That(afterWheel).IsEqualTo(Enabled);
        await Assert.That(afterPress).IsEqualTo((None, string.Empty));
        await Assert.That(wheelHandled).IsEqualTo("True,False");
    }

    /// <summary>Verifies the key tips are dismissed on request, when the window moves and when it changes its size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissingMovingAndResizingLeaveTheMode()
    {
        var (afterDismiss, shownAgain, afterMove, afterResize) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            scene.TapAlt();
            KeyTipService.DismissKeyTips();
            var dismissed = (KeyTipScene.State, scene.ShownKeyTips);
            scene.TapAlt();
            var again = scene.ShownKeyTips;
            scene.Window.Left = KeyTipScene.TargetWidth;
            var moved = (KeyTipScene.State, scene.ShownKeyTips);
            scene.TapAlt();
            scene.Window.Width += KeyTipScene.TargetWidth;
            scene.Window.UpdateLayout();
            return (dismissed, again, moved, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(afterDismiss).IsEqualTo((None, string.Empty));
        await Assert.That(shownAgain).IsEqualTo(AllShown);
        await Assert.That(afterMove).IsEqualTo((None, string.Empty));
        await Assert.That(afterResize).IsEqualTo((None, string.Empty));
    }

    /// <summary>
    /// Verifies the elements with key tips follow the tree: one that loses its key tip or leaves the tree shows none, and one that
    /// joins the tree shows its key tip the next time.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RegisteredElementsFollowTheTree()
    {
        var (afterRemoval, afterAddition) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            var second = scene.Panel.Children[1];
            var third = scene.Panel.Children[2];
            KeyTipService.SetKeyTip(second, null!);
            scene.Panel.Children.Remove(third);
            Settle(scene);
            scene.TapAlt();
            var removed = scene.ShownKeyTips;
            KeyTipService.DismissKeyTips();
            _ = scene.Panel.Children.Add(third);
            _ = scene.Panel.Children.Add(KeyTipScene.CreateTarget("n"));
            Settle(scene);
            scene.TapAlt();
            return (removed, scene.ShownKeyTips);
        });

        await Assert.That(afterRemoval).IsEqualTo("A");
        await Assert.That(afterAddition).IsEqualTo("A,BD,N");
    }

    /// <summary>Creates a scene with three elements whose key tips are the three of the tests.</summary>
    /// <returns>The scene.</returns>
    private static KeyTipScene CreateScene() =>
        new(KeyTipScene.CreateTarget(First), KeyTipScene.CreateTarget(Second), KeyTipScene.CreateTarget(Third));

    /// <summary>Brings the layout of a scene up to date and lets the elements that joined or left its tree know.</summary>
    /// <param name="scene">The scene.</param>
    private static void Settle(KeyTipScene scene)
    {
        scene.Window.UpdateLayout();
        KeyTipScene.Pump();
    }
}
