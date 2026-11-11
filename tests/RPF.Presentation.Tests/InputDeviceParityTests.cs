// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the keyboard, input-method and mouse parity members.</summary>
[NotInParallel]
public class InputDeviceParityTests
{
    /// <summary>Stores the wheel delta used by the tests.</summary>
    private const int WheelDelta = 120;

    /// <summary>Verifies that untouched keys report no state.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UntouchedKeyIsUp()
    {
        await Assert.That(Keyboard.IsKeyUp(Key.Z)).IsTrue();
        await Assert.That(Keyboard.IsKeyDown(Key.Z)).IsFalse();
        await Assert.That(Keyboard.GetKeyStates(Key.Z)).IsEqualTo(KeyStates.None);
    }

    /// <summary>Verifies that an out-of-range key is rejected.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GetKeyStatesRejectsInvalidKey()
    {
        await Assert.That(static () => Keyboard.GetKeyStates((Key)(-1))).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>Verifies that key events update the tracked key state.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task KeyEventsTrackKeyState()
    {
        UIElement element = new();
        element.RaiseEvent(new KeyEventArgs(Key.Q) { RoutedEvent = UIElement.PreviewKeyDownEvent });
        await Assert.That(Keyboard.IsKeyDown(Key.Q)).IsTrue();
        element.RaiseEvent(new KeyEventArgs(Key.Q) { RoutedEvent = UIElement.PreviewKeyUpEvent });
        await Assert.That(Keyboard.IsKeyDown(Key.Q)).IsFalse();
    }

    /// <summary>Verifies that attached keyboard handlers require an input element.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AddHandlerRejectsNonInputElement()
    {
        await Assert.That(static () => Keyboard.AddKeyDownHandler(new(), static (_, _) => { })).Throws<ArgumentException>();
    }

    /// <summary>Verifies that input-method state changes raise the state-changed event.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InputMethodStateChangeRaisesEvent()
    {
        var method = InputMethod.Current;
        var raised = 0;
        InputMethodStateChangedEventHandler handler = (_, _) => raised++;
        method.StateChanged += handler;
        method.ImeState = InputMethodState.On;
        method.ImeState = InputMethodState.On;
        method.StateChanged -= handler;
        method.ImeState = InputMethodState.DoNotCare;
        await Assert.That(raised).IsEqualTo(1);
    }

    /// <summary>Verifies that the preferred IME attached properties round-trip.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PreferredImeStateRoundTrips()
    {
        DependencyObject target = new();
        await Assert.That(InputMethod.GetPreferredImeState(target)).IsEqualTo(InputMethodState.DoNotCare);
        InputMethod.SetPreferredImeState(target, InputMethodState.Off);
        InputMethod.SetIsInputMethodSuspended(target, true);
        await Assert.That(InputMethod.GetPreferredImeState(target)).IsEqualTo(InputMethodState.Off);
        await Assert.That(InputMethod.GetIsInputMethodSuspended(target)).IsTrue();
    }

    /// <summary>Verifies the wheel event arguments derive from mouse event arguments.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MouseWheelEventArgsDeriveFromMouseEventArgs()
    {
        MouseWheelEventArgs args = new(Mouse.PrimaryDevice, 1, WheelDelta);
        await Assert.That(args is MouseEventArgs).IsTrue();
        await Assert.That(args.Delta).IsEqualTo(WheelDelta);
    }

    /// <summary>Verifies the accepts-return attached property round-trips.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AcceptsReturnRoundTrips()
    {
        DependencyObject target = new();
        await Assert.That(KeyboardNavigation.GetAcceptsReturn(target)).IsFalse();
        KeyboardNavigation.SetAcceptsReturn(target, true);
        await Assert.That(KeyboardNavigation.GetAcceptsReturn(target)).IsTrue();
    }
}
