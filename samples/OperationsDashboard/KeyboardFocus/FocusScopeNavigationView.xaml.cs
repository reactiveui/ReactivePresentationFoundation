// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace KeyboardFocusSample;

/// <summary>Exercises nested logical focus scopes, restoration and keyboard-only focus visuals.</summary>
public partial class FocusScopeNavigationView : System.Windows.Controls.UserControl
{
    /// <summary>The number of logical focus acquisitions observed during the current scenario.</summary>
    private int _logicalGot;

    /// <summary>The number of keyboard focus acquisitions observed during the current scenario.</summary>
    private int _keyboardGot;

    /// <summary>Initializes a new instance of the <see cref="FocusScopeNavigationView"/> class.</summary>
    public FocusScopeNavigationView()
    {
        InitializeComponent();
        SuppressedTarget.FocusVisualStyle = null;
        Track(OuterFirst);
        Track(OuterSecond);
        Track(InnerFirst);
        Track(InnerSecond);
        Track(OutsideTarget);
        Track(SuppressedTarget);
    }

    /// <summary>Runs the deterministic nested-scope compatibility scenario.</summary>
    /// <returns>Whether focus memory, restoration, events and focus-visual contracts match WPF.</returns>
    public bool RunScenario()
    {
        _logicalGot = 0;
        _keyboardGot = 0;

        var pass = OuterFirst.Focus();
        pass &= ReferenceEquals(FocusManager.GetFocusedElement(OuterScope), OuterFirst);
        pass &= InnerSecond.Focus();
        pass &= ReferenceEquals(FocusManager.GetFocusedElement(InnerScope), InnerSecond);
        pass &= ReferenceEquals(FocusManager.GetFocusedElement(OuterScope), OuterFirst);
        pass &= OuterFirst.IsFocused && InnerSecond.IsFocused && InnerSecond.IsKeyboardFocused;

        pass &= OutsideTarget.Focus();
        var outerRequest = OuterScope.Focus();
        pass &= !outerRequest && OuterFirst.IsKeyboardFocused;
        pass &= OutsideTarget.Focus();
        var innerRequest = InnerScope.Focus();
        pass &= !innerRequest && InnerSecond.IsKeyboardFocused;

        var cue = FindResource("ScopeCueStyle") as System.Windows.Style;
        pass &= ReferenceEquals(OuterFirst.FocusVisualStyle, cue);
        pass &= SuppressedTarget.FocusVisualStyle is null;
        pass &= _logicalGot > 0 && _keyboardGot > 0;

        Status.Text = $"Nested logical focus, restoration and focus visuals: {(pass ? "PASS" : "FAIL")} | " +
            $"outer={Describe(FocusManager.GetFocusedElement(OuterScope))} | inner={Describe(FocusManager.GetFocusedElement(InnerScope))} | " +
            $"keyboard={Describe(Keyboard.FocusedElement)}";
        UpdateEventStatus();
        return pass;
    }

    /// <summary>Subscribes one target to the independent logical and keyboard focus events.</summary>
    /// <param name="element">The target to observe.</param>
    private void Track(System.Windows.UIElement element)
    {
        element.GotFocus += OnLogicalGotFocus;
        element.GotKeyboardFocus += OnKeyboardGotFocus;
    }

    /// <summary>Counts logical focus acquisition.</summary>
    /// <param name="sender">The logical target.</param>
    /// <param name="args">The routed event data.</param>
    private void OnLogicalGotFocus(object sender, System.Windows.RoutedEventArgs args)
    {
        _logicalGot++;
        UpdateEventStatus();
    }

    /// <summary>Counts keyboard focus acquisition independently of logical focus.</summary>
    /// <param name="sender">The keyboard target.</param>
    /// <param name="args">The routed event data.</param>
    private void OnKeyboardGotFocus(object sender, System.Windows.RoutedEventArgs args)
    {
        _keyboardGot++;
        UpdateEventStatus();
    }

    /// <summary>Runs the complete scope scenario from the interactive command.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRunScenario(object sender, System.Windows.RoutedEventArgs args) => RunScenario();

    /// <summary>Requests restoration of the outer scope's remembered target.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRestoreOuter(object sender, System.Windows.RoutedEventArgs args)
    {
        var request = OuterScope.Focus();
        Status.Text = $"Outer scope request={request}; restored={Describe(Keyboard.FocusedElement)}";
    }

    /// <summary>Requests restoration of the nested scope's remembered target.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRestoreInner(object sender, System.Windows.RoutedEventArgs args)
    {
        var request = InnerScope.Focus();
        Status.Text = $"Inner scope request={request}; restored={Describe(Keyboard.FocusedElement)}";
    }

    /// <summary>Refreshes the separate logical and keyboard event receipt.</summary>
    private void UpdateEventStatus() => EventStatus.Text = $"Logical GotFocus events={_logicalGot} | GotKeyboardFocus events={_keyboardGot}";

    /// <summary>Returns a stable display name for a sample target.</summary>
    /// <param name="value">The target to identify.</param>
    /// <returns>A stable target description.</returns>
    private string Describe(object? value)
    {
        if (ReferenceEquals(value, OuterFirst))
        {
            return nameof(OuterFirst);
        }

        if (ReferenceEquals(value, OuterSecond))
        {
            return nameof(OuterSecond);
        }

        if (ReferenceEquals(value, InnerFirst))
        {
            return nameof(InnerFirst);
        }

        if (ReferenceEquals(value, InnerSecond))
        {
            return nameof(InnerSecond);
        }

        if (ReferenceEquals(value, OutsideTarget))
        {
            return nameof(OutsideTarget);
        }

        return ReferenceEquals(value, SuppressedTarget) ? nameof(SuppressedTarget) : value?.GetType().Name ?? "none";
    }
}
