// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Checks endpoint keyboard input against the same native WPF contract.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class ScrollViewerKeyboardEndpointTests
{
    /// <summary>The allocated viewport dimension.</summary>
    private const double Allocation = 100;

    /// <summary>The initial horizontal and vertical offset.</summary>
    private const double InitialOffset = 20;

    /// <summary>The overflowing content width.</summary>
    private const double ContentWidth = 320;

    /// <summary>The overflowing content height.</summary>
    private const double ContentHeight = 240;

    /// <summary>Endpoint keys change only their designated axis, respecting Alt and handled input.</summary>
    /// <param name="end">Whether the input is End rather than Home.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <param name="handled">Whether a descendant already handled the input.</param>
    /// <param name="descendant">Whether the event originates in the scrolled content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, ModifierKeys.None, false, false)]
    [Arguments(true, ModifierKeys.None, false, false)]
    [Arguments(false, ModifierKeys.Control, false, false)]
    [Arguments(true, ModifierKeys.Control, false, false)]
    [Arguments(true, ModifierKeys.Control | ModifierKeys.Shift, false, false)]
    [Arguments(true, ModifierKeys.Control | ModifierKeys.Alt, false, false)]
    [Arguments(true, ModifierKeys.Control, true, false)]
    [Arguments(true, ModifierKeys.Control, false, true)]
    public async Task EndpointKeysPreserveOtherAxis(bool end, ModifierKeys modifiers, bool handled, bool descendant)
    {
        var content = new Border { Width = ContentWidth, Height = ContentHeight };
        var viewer = new ScrollViewer
        {
            Content = content,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        viewer.Measure(new(Allocation, Allocation));
        viewer.Arrange(new(0, 0, Allocation, Allocation));
        viewer.UpdateLayout();
        viewer.ScrollToHorizontalOffset(InitialOffset);
        viewer.ScrollToVerticalOffset(InitialOffset);
        viewer.UpdateLayout();
        var args = CreateKey(end ? Key.End : Key.Home, modifiers);
        args.RoutedEvent = UIElement.KeyDownEvent;
        args.Handled = handled;
        (descendant ? content : (UIElement)viewer).RaiseEvent(args);
        viewer.UpdateLayout();
        var ignored = handled || (modifiers & ModifierKeys.Alt) != 0;
        var vertical = (modifiers & ModifierKeys.Control) != 0;
        var expectedHorizontal = ExpectedOffset(ignored, !vertical, end, viewer.ScrollableWidth);
        var expectedVertical = ExpectedOffset(ignored, vertical, end, viewer.ScrollableHeight);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(expectedHorizontal);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(expectedVertical);
        await Assert.That(args.Handled).IsEqualTo(handled || !ignored);
    }

    /// <summary>Unrelated keys remain available to ancestors and application handlers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherKeysRemainUnhandled()
    {
        var viewer = new ScrollViewer();
        var args = CreateKey(Key.A, ModifierKeys.None);
        args.RoutedEvent = UIElement.KeyDownEvent;
        viewer.RaiseEvent(args);
        await Assert.That(args.Handled).IsFalse();
    }

    /// <summary>Computes the endpoint of the affected axis while preserving the other axis.</summary>
    /// <param name="ignored">Whether input was ignored.</param>
    /// <param name="changedAxis">Whether this axis receives the input.</param>
    /// <param name="end">Whether the input requests the end.</param>
    /// <param name="maximum">The scrollable extent.</param>
    /// <returns>The expected physical offset.</returns>
    private static double ExpectedOffset(bool ignored, bool changedAxis, bool end, double maximum)
    {
        var endpoint = end ? maximum : 0;
        return ignored || !changedAxis ? InitialOffset : endpoint;
    }

    /// <summary>Creates platform-appropriate routed input with deterministic modifier state.</summary>
    /// <param name="key">The endpoint key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>The event arguments.</returns>
    private static KeyEventArgs CreateKey(Key key, ModifierKeys modifiers)
    {
#if NATIVE_WPF
        return new(new TestKeyboard(modifiers), new TestSource(), 0, key);
#else
        return new(key, modifiers);
#endif
    }

#if NATIVE_WPF
    /// <summary>Supplies deterministic modifier states to native WPF without injecting desktop input.</summary>
    /// <param name="modifiers">The held modifiers.</param>
    private sealed class TestKeyboard(ModifierKeys modifiers) : KeyboardDevice(InputManager.Current)
    {
        /// <inheritdoc/>
        protected override KeyStates GetKeyStatesFromSystem(Key key) => key switch
        {
            Key.LeftCtrl when (modifiers & ModifierKeys.Control) != 0 => KeyStates.Down,
            Key.LeftAlt when (modifiers & ModifierKeys.Alt) != 0 => KeyStates.Down,
            Key.LeftShift when (modifiers & ModifierKeys.Shift) != 0 => KeyStates.Down,
            _ => KeyStates.None,
        };
    }

    /// <summary>Supplies the source required by native keyboard event arguments.</summary>
    private sealed class TestSource : PresentationSource
    {
        /// <inheritdoc/>
        public override System.Windows.Media.Visual RootVisual { get; set; } = null!;

        /// <inheritdoc/>
        public override bool IsDisposed => false;

        /// <inheritdoc/>
        protected override System.Windows.Media.CompositionTarget GetCompositionTargetCore() => null!;
    }
#endif
}
