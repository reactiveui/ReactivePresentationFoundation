// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace KeyboardFocusSample;

/// <summary>Exercises geometry-based directional focus prediction and movement.</summary>
public partial class DirectionalNavigationView : System.Windows.Controls.UserControl
{
    /// <summary>Initializes a new instance of the <see cref="DirectionalNavigationView"/> class.</summary>
    public DirectionalNavigationView() => InitializeComponent();

    /// <summary>Runs deterministic geometry, purity and committed movement checks.</summary>
    /// <returns>Whether each directional check passed.</returns>
    public bool RunScenario()
    {
        UpdateLayout();
        var pass = VerifyDirection(FocusNavigationDirection.Left, WestButton)
            && VerifyDirection(FocusNavigationDirection.Right, EastButton)
            && VerifyDirection(FocusNavigationDirection.Up, NorthButton)
            && VerifyDirection(FocusNavigationDirection.Down, SouthButton);
        Status.Text = $"Geometry and pure prediction in all four directions: {(pass ? "PASS" : "FAIL")}";
        return pass;
    }

    /// <summary>Verifies pure prediction and committed movement in one direction.</summary>
    /// <param name="direction">The requested direction.</param>
    /// <param name="expected">The expected geometric target.</param>
    /// <returns>Whether prediction and movement matched.</returns>
    private bool VerifyDirection(FocusNavigationDirection direction, System.Windows.UIElement expected)
    {
        var focused = CenterButton.Focus();
        var predicted = CenterButton.PredictFocus(direction);
        var purePrediction = ReferenceEquals(predicted, expected) && CenterButton.IsKeyboardFocused;
        var moved = CenterButton.MoveFocus(new(direction)) && expected.IsKeyboardFocused;
        return focused && purePrediction && moved;
    }

    /// <summary>Runs the complete directional scenario from the interactive command.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRunScenario(object sender, System.Windows.RoutedEventArgs args) => RunScenario();

    /// <summary>Displays the pure rightward prediction.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnPredictRight(object sender, System.Windows.RoutedEventArgs args)
    {
        _ = CenterButton.Focus();
        var predicted = CenterButton.PredictFocus(FocusNavigationDirection.Right);
        Status.Text = $"PredictFocus(Right) -> {Describe(predicted)} | focus remains {Describe(Keyboard.FocusedElement)}";
    }

    /// <summary>Commits one rightward focus move.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnMoveRight(object sender, System.Windows.RoutedEventArgs args)
    {
        _ = CenterButton.Focus();
        var moved = CenterButton.MoveFocus(new(FocusNavigationDirection.Right));
        Status.Text = $"MoveFocus(Right) accepted={moved} | focused={Describe(Keyboard.FocusedElement)}";
    }

    /// <summary>Returns a stable display name for a directional target.</summary>
    /// <param name="value">The target to identify.</param>
    /// <returns>A stable target description.</returns>
    private string Describe(object? value)
    {
        if (ReferenceEquals(value, NorthButton))
        {
            return nameof(NorthButton);
        }

        if (ReferenceEquals(value, WestButton))
        {
            return nameof(WestButton);
        }

        if (ReferenceEquals(value, CenterButton))
        {
            return nameof(CenterButton);
        }

        if (ReferenceEquals(value, EastButton))
        {
            return nameof(EastButton);
        }

        return ReferenceEquals(value, SouthButton) ? nameof(SouthButton) : value?.GetType().Name ?? "none";
    }
}
