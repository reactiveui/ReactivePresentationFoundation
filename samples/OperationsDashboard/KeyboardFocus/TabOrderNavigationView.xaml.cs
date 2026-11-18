// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace KeyboardFocusSample;

/// <summary>Exercises WPF tab ordering, stable duplicate indices and tab-stop eligibility.</summary>
public partial class TabOrderNavigationView : System.Windows.Controls.UserControl
{
    /// <summary>Initializes a new instance of the <see cref="TabOrderNavigationView"/> class.</summary>
    public TabOrderNavigationView() => InitializeComponent();

    /// <summary>Runs the deterministic tab-order compatibility scenario.</summary>
    /// <returns>Whether every expected focus transition occurred.</returns>
    public bool RunScenario()
    {
        var pass = FirstButton.Focus();
        pass &= MoveTo(FirstButton, TiedFirstButton);
        pass &= MoveTo(TiedFirstButton, TiedSecondButton);
        pass &= MoveTo(TiedSecondButton, LateButton);
        pass &= MoveTo(LateButton, FirstButton);
        pass &= !SkippedButton.IsKeyboardFocused;
        Status.Text = $"TabIndex, stable ties, IsTabStop and Cycle: {(pass ? "PASS" : "FAIL")} | focused={Describe(Keyboard.FocusedElement)}";
        return pass;
    }

    /// <summary>Moves to and verifies one expected tab target.</summary>
    /// <param name="source">The current focus target.</param>
    /// <param name="expected">The expected next target.</param>
    /// <returns>Whether movement succeeded and selected the expected target.</returns>
    private static bool MoveTo(System.Windows.UIElement source, System.Windows.UIElement expected) =>
        source.MoveFocus(new(FocusNavigationDirection.Next)) && expected.IsKeyboardFocused;

    /// <summary>Runs the complete tab-order scenario from the interactive command.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRunScenario(object sender, System.Windows.RoutedEventArgs args) => RunScenario();

    /// <summary>Shows that IsTabStop does not prohibit programmatic focus.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnFocusSkipped(object sender, System.Windows.RoutedEventArgs args)
    {
        var accepted = SkippedButton.Focus();
        Status.Text = $"Programmatic focus ignores IsTabStop: {(accepted && SkippedButton.IsKeyboardFocused ? "PASS" : "FAIL")}";
    }

    /// <summary>Returns a stable display name for a tab-order target.</summary>
    /// <param name="value">The target to identify.</param>
    /// <returns>A stable target description.</returns>
    private string Describe(object? value)
    {
        if (ReferenceEquals(value, LateButton))
        {
            return nameof(LateButton);
        }

        if (ReferenceEquals(value, SkippedButton))
        {
            return nameof(SkippedButton);
        }

        if (ReferenceEquals(value, FirstButton))
        {
            return nameof(FirstButton);
        }

        if (ReferenceEquals(value, TiedFirstButton))
        {
            return nameof(TiedFirstButton);
        }

        return ReferenceEquals(value, TiedSecondButton) ? nameof(TiedSecondButton) : value?.GetType().Name ?? "none";
    }
}
