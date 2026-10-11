// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies platform input routing and keyboard packet validation.</summary>
[NotInParallel]
public sealed class WindowInputDispatcherTests
{
    /// <summary>The ABI code for the A key.</summary>
    private const uint AKeyCode = 13;

    /// <summary>The ABI code for the Tab key.</summary>
    private const uint TabKeyCode = 2;

    /// <summary>The ABI key-release event kind.</summary>
    private const uint KeyRelease = 2;

    /// <summary>The ABI committed-text event kind.</summary>
    private const uint CommittedText = 3;

    /// <summary>The ABI Control modifier.</summary>
    private const uint ControlModifier = 2;

    /// <summary>The ABI Shift modifier.</summary>
    private const uint ShiftModifier = 4;

    /// <summary>The expected number of key transitions.</summary>
    private const int KeyTransitionCount = 2;

    /// <summary>The keyboard ABI packet size.</summary>
    private const uint PacketSize = 24;

    /// <summary>The incompatible ABI error.</summary>
    private const int IncompatibleAbi = -2;

    /// <summary>Routes a slider drag outside the hit bounds and ends capture on release.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SliderDragRetainsTargetUntilRelease()
    {
        const int TrackLength = 100;
        const int CrossExtent = 20;
        const int RootWidth = 200;
        const int StartCenter = 6;
        const int CrossCenter = 10;
        var root = new Grid();
        var slider = new Slider { Width = TrackLength, Height = CrossExtent, IsMoveToPointEnabled = true };
        _ = root.Children.Add(slider);
        root.Measure(new(RootWidth, TrackLength));
        root.Arrange(new(0, 0, RootWidth, TrackLength));
        var input = new WindowInputDispatcher(root);
        var x = slider.Bounds.X;
        var y = slider.Bounds.Y;
        input.PointerPressed(new(x + StartCenter, y + CrossCenter));
        input.PointerMoved(new(x + RootWidth, y + CrossCenter));
        var dragged = slider.Value;
        input.PointerReleased(new(x + RootWidth, y + CrossCenter));
        input.PointerMoved(new(x + StartCenter, y + CrossCenter));
        var released = slider.Value;
        _ = Keyboard.Focus(null);
        await Assert.That(dragged).IsEqualTo(CrossCenter);
        await Assert.That(released).IsEqualTo(CrossCenter);
    }

    /// <summary>Physical key modifiers and repeat flags bubble from the focused target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PhysicalKeysBubbleWithModifiersAndRepeat()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var events = new List<KeyEventArgs>();
        root.KeyDown += (_, e) => events.Add(e);
        root.KeyUp += (_, e) => events.Add(e);
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = AKeyCode, Modifiers = ControlModifier | ShiftModifier, Repeat = 1 });
        input.Dispatch(new() { Version = 1, Kind = KeyRelease, Key = AKeyCode, Modifiers = ControlModifier });
        var focused = target.IsKeyboardFocused;
        input.Deactivate();
        await Assert.That(focused).IsTrue();
        await Assert.That(events.Count).IsEqualTo(KeyTransitionCount);
        await Assert.That(events[0].Key).IsEqualTo(Key.A);
        await Assert.That(events[0].Modifiers).IsEqualTo(ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(events[0].IsRepeat).IsTrue();
        await Assert.That(events[1].RoutedEvent).IsEqualTo(UIElement.KeyUpEvent);
        await Assert.That(events[0].Source).IsEqualTo(target);
    }

    /// <summary>Committed non-BMP Unicode remains intact and control shortcuts do not insert text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnicodeScalarsRouteIndependentlyOfPhysicalKeys()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var text = string.Empty;
        target.TextInput += (_, e) => text += e.Text;
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);
        const uint LetterA = 65;
        const uint LineFeed = 10;
        const uint AltGr = 3;
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 0x1F642 });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 0xE9 });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = LetterA, Modifiers = ControlModifier });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = LineFeed });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 0x20AC, Modifiers = AltGr });
        input.Deactivate();
        await Assert.That(text).IsEqualTo("🙂é€");
    }

    /// <summary>
    /// The keys and the text a host reports are staged through the input manager, so the monitors of the pipeline see each event before it
    /// is routed and again after it, in the order the focused element receives them.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeysAndTextAreStagedThroughTheInputPipeline()
    {
        const uint LetterA = 65;
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        List<RoutedEvent> staged = [];
        List<RoutedEvent> processed = [];
        List<object> sources = [];
        var manager = InputManager.Current;
        PreProcessInputEventHandler before = (_, e) => staged.Add(e.StagingItem.Input.RoutedEvent);
        ProcessInputEventHandler after = (_, e) =>
        {
            processed.Add(e.StagingItem.Input.RoutedEvent);
            sources.Add(e.StagingItem.Input.Source);
        };
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);

        manager.PreProcessInput += before;
        manager.PostProcessInput += after;
        try
        {
            input.Dispatch(new() { Version = 1, Kind = 1, Key = AKeyCode });
            input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = LetterA });
            input.Dispatch(new() { Version = 1, Kind = KeyRelease, Key = AKeyCode });
        }
        finally
        {
            manager.PreProcessInput -= before;
            manager.PostProcessInput -= after;
            input.Deactivate();
        }

        RoutedEvent[] expected =
        [
            UIElement.PreviewKeyDownEvent, UIElement.KeyDownEvent, UIElement.PreviewTextInputEvent, UIElement.TextInputEvent,
            UIElement.PreviewKeyUpEvent, UIElement.KeyUpEvent,
        ];
        await Assert.That(staged.SequenceEqual(expected)).IsTrue();
        await Assert.That(processed.SequenceEqual(expected)).IsTrue();
        await Assert.That(sources.TrueForAll(source => ReferenceEquals(source, target))).IsTrue();
    }

    /// <summary>Associated nonvisual content receives native key packets and bubbles through its visual host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PhysicalKeysRouteFromAssociatedContentElement()
    {
        var root = new Grid();
        var host = new UIElement();
        var content = new ContentElement { Focusable = true };
        _ = root.Children.Add(host);
        ContentOperations.SetParent(content, host);
        var contentPresses = 0;
        var rootPresses = 0;
        content.KeyDown += (_, _) => contentPresses++;
        root.KeyDown += (_, _) => rootPresses++;
        var accepted = content.Focus();
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = AKeyCode });
        input.Deactivate();
        ContentOperations.SetParent(content, null);

        await Assert.That(accepted).IsTrue();
        await Assert.That(contentPresses).IsEqualTo(1);
        await Assert.That(rootPresses).IsEqualTo(1);
        await Assert.That(content.IsKeyboardFocused).IsFalse();
    }

    /// <summary>Tab wraps in visual order and skips disabled descendants.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TabTraversesEnabledTargetsAndShiftReverses()
    {
        var root = new Grid();
        var first = new UIElement { Focusable = true };
        var disabled = new UIElement { Focusable = true, IsEnabled = false };
        var last = new UIElement { Focusable = true };
        _ = root.Children.Add(first);
        _ = root.Children.Add(disabled);
        _ = root.Children.Add(last);
        _ = Keyboard.Focus(null);
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var firstSelected = first.IsKeyboardFocused;
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var lastSelected = last.IsKeyboardFocused;
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var wrapped = first.IsKeyboardFocused;
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode, Modifiers = ShiftModifier });
        var reversed = last.IsKeyboardFocused;
        input.Deactivate();
        await Assert.That(firstSelected).IsTrue();
        await Assert.That(lastSelected).IsTrue();
        await Assert.That(wrapped).IsTrue();
        await Assert.That(reversed).IsTrue();
    }

    /// <summary>Physical Tab packets use the shared WPF-compatible tab order and tab-stop rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PhysicalTabUsesKeyboardNavigationProperties()
    {
        const int LateTabIndex = 20;
        const int SkippedTabIndex = -10;
        var root = new Grid();
        var late = new Button { Content = "late", TabIndex = LateTabIndex };
        var skipped = new Button { Content = "skipped", TabIndex = SkippedTabIndex, IsTabStop = false };
        var first = new Button { Content = "first", TabIndex = -1 };
        _ = root.Children.Add(late);
        _ = root.Children.Add(skipped);
        _ = root.Children.Add(first);
        _ = Keyboard.Focus(null);

        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var negativeTabIndexSelected = first.IsKeyboardFocused;
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var skippedTabStop = late.IsKeyboardFocused && !skipped.IsKeyboardFocused;
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode, Modifiers = ShiftModifier });
        var reverseUsesSameOrder = first.IsKeyboardFocused;
        input.Deactivate();

        await Assert.That(negativeTabIndexSelected).IsTrue();
        await Assert.That(skippedTabStop).IsTrue();
        await Assert.That(reverseUsesSameOrder).IsTrue();
    }

    /// <summary>A valid framework refusal does not fall through to legacy focus traversal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PhysicalTabPreservesAllExcludedFrameworkTargets()
    {
        var root = new Grid();
        var first = new Button { IsTabStop = false };
        var second = new Button { IsTabStop = false };
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        _ = first.Focus();

        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var firstPreserved = first.IsKeyboardFocused;
        var secondExcluded = !second.IsKeyboardFocused;
        input.Deactivate();

        await Assert.That(firstPreserved).IsTrue();
        await Assert.That(secondExcluded).IsTrue();
    }

    /// <summary>Ctrl+Tab uses ControlTabNavigation independently of ordinary Tab navigation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PhysicalControlTabUsesDedicatedContainerMode()
    {
        var root = new StackPanel();
        var group = new StackPanel();
        var first = new Button { Content = "first" };
        var last = new Button { Content = "last" };
        var after = new Button { Content = "after" };
        _ = group.Children.Add(first);
        _ = group.Children.Add(last);
        _ = root.Children.Add(group);
        _ = root.Children.Add(after);
        KeyboardNavigation.SetTabNavigation(group, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(group, KeyboardNavigationMode.Continue);

        var input = new WindowInputDispatcher(root);
        _ = last.Focus();
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var ordinaryTabCycles = first.IsKeyboardFocused;
        _ = last.Focus();
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode, Modifiers = ControlModifier });
        var controlTabContinues = after.IsKeyboardFocused;
        input.Deactivate();

        await Assert.That(ordinaryTabCycles).IsTrue();
        await Assert.That(controlTabContinues).IsTrue();
    }

    /// <summary>A handled Tab remains with the control that consumed it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandledTabDoesNotMoveFocus()
    {
        var root = new Grid();
        var first = new UIElement { Focusable = true };
        var second = new UIElement { Focusable = true };
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        first.KeyDown += static (_, e) => e.Handled = true;
        _ = first.Focus();
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        var stillFocused = first.IsKeyboardFocused;
        input.Deactivate();
        await Assert.That(stillFocused).IsTrue();
    }

    /// <summary>Disabled ancestors and another window cannot receive this window's input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DispatchDoesNotReachDisabledOrForeignTrees()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var presses = 0;
        target.KeyDown += (_, _) => presses++;
        _ = target.Focus();
        root.IsEnabled = false;
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = AKeyCode });
        new WindowInputDispatcher(new Grid()).Dispatch(new() { Version = 1, Kind = 1, Key = AKeyCode });
        _ = Keyboard.Focus(null);
        await Assert.That(presses).IsEqualTo(0);
    }

    /// <summary>Empty trees and foreign focused elements cannot acquire or clear another window's focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyAndForeignTreesPreserveFocusIsolation()
    {
        var foreign = new UIElement { Focusable = true };
        _ = foreign.Focus();
        var input = new WindowInputDispatcher(new Grid());
        input.Dispatch(new() { Version = 1, Kind = 1, Key = AKeyCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabKeyCode });
        input.Deactivate();
        var stillFocused = foreign.IsKeyboardFocused;
        _ = Keyboard.Focus(null);
        input.Deactivate();
        await Assert.That(stillFocused).IsTrue();
    }

    /// <summary>Pointer input uses target-local coordinates and cannot focus a disabled subtree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerPressFocusesEnabledTargetWithLocalCoordinates()
    {
        const int RootDimension = 200;
        const int InnerDimension = 100;
        const int InnerOffset = 10;
        const int TargetOffset = 30;
        const int TargetDimension = 25;
        const int LocalOffset = 5;
        var root = new Grid();
        var inner = new Grid();
        var target = new PointerProbe { Focusable = true };
        _ = root.Children.Add(inner);
        _ = inner.Children.Add(target);
        root.Arrange(new(0, 0, RootDimension, RootDimension));
        inner.Arrange(new(InnerOffset, InnerOffset, InnerDimension, InnerDimension));
        target.Arrange(new(TargetOffset, TargetOffset, TargetDimension, TargetDimension));
        var input = new WindowInputDispatcher(root);
        var click = new Point(InnerOffset + TargetOffset + LocalOffset, InnerOffset + TargetOffset + LocalOffset);
        input.PointerPressed(click);
        var focused = target.IsKeyboardFocused;
        var position = target.Position;
        input.Deactivate();
        inner.IsEnabled = false;
        input.PointerPressed(click);
        var disabledFocus = target.IsKeyboardFocused;
        await Assert.That(focused).IsTrue();
        await Assert.That(position).IsEqualTo(new(LocalOffset, LocalOffset));
        await Assert.That(disabledFocus).IsFalse();
    }

    /// <summary>Malformed packets are rejected before control dispatch.</summary>
    /// <param name="version">The packet version.</param>
    /// <param name="kind">The event kind.</param>
    /// <param name="key">The key code.</param>
    /// <param name="scalar">The Unicode scalar.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="repeat">The repeat flag.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(2U, 1U, 13U, 0U, 0U, 0U)]
    [Arguments(1U, 5U, 13U, 0U, 0U, 0U)]
    [Arguments(1U, 1U, 999U, 0U, 0U, 0U)]
    [Arguments(1U, 3U, 0U, 0xD800U, 0U, 0U)]
    [Arguments(1U, 3U, 0U, 0xFFFFFFFFU, 0U, 0U)]
    [Arguments(1U, 1U, 13U, 0U, 16U, 0U)]
    [Arguments(1U, 1U, 13U, 0U, 0U, 2U)]
    public async Task MalformedPacketsAreRejected(uint version, uint kind, uint key, uint scalar, uint modifiers, uint repeat)
    {
        var input = new WindowInputDispatcher(new Grid());
        await Assert.That(() => input.Dispatch(new() { Version = version, Kind = kind, Key = key, Scalar = scalar, Modifiers = modifiers, Repeat = repeat })).Throws<InvalidOperationException>();
    }

    /// <summary>The keyboard packet keeps the 24-byte version-one layout the backends write.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardPacketKeepsItsVersionOneSize()
    {
        await Assert.That(Unsafe.SizeOf<NativeInputEvent>()).IsEqualTo((int)PacketSize);
    }

    /// <summary>Records element-local pointer input.</summary>
    private sealed class PointerProbe : UIElement
    {
        /// <summary>Gets the last pointer position.</summary>
        internal Point Position { get; private set; }

        /// <inheritdoc/>
        protected override void OnPointerPressed(Point position) => Position = position;
    }
}
