// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace KeyboardFocusSample;

/// <summary>Displays and verifies every WPF keyboard-navigation container mode.</summary>
public partial class ContainerNavigationView : System.Windows.Controls.UserControl
{
    /// <summary>Initializes a new instance of the <see cref="ContainerNavigationView"/> class.</summary>
    public ContainerNavigationView() => InitializeComponent();

    /// <summary>Runs deterministic mode metadata, cycle and containment checks.</summary>
    /// <returns>Whether all mode checks passed.</returns>
    public bool RunScenario()
    {
        var modes = new[]
        {
            (Element: ContinueGroup, Mode: KeyboardNavigationMode.Continue),
            (Element: LocalGroup, Mode: KeyboardNavigationMode.Local),
            (Element: OnceGroup, Mode: KeyboardNavigationMode.Once),
            (Element: CycleGroup, Mode: KeyboardNavigationMode.Cycle),
            (Element: NoneGroup, Mode: KeyboardNavigationMode.None),
            (Element: ContainedGroup, Mode: KeyboardNavigationMode.Contained),
        };
        var modesPass = Array.TrueForAll(
            modes,
            static item => KeyboardNavigation.GetTabNavigation(item.Element) == item.Mode);

        var cyclePass = CycleLast.Focus() &&
            CycleLast.MoveFocus(new(FocusNavigationDirection.Next)) && CycleFirst.IsKeyboardFocused;

        var request = new TraversalRequest(FocusNavigationDirection.Next) { Wrapped = true };
        var containedPass = ContainedLast.Focus() && !ContainedLast.MoveFocus(request) && ContainedLast.IsKeyboardFocused;
        var noneProgrammaticPass = NoneFirst.Focus() && NoneFirst.IsKeyboardFocused;
        var pass = modesPass && cyclePass && containedPass && noneProgrammaticPass;
        Status.Text = $"All modes, Cycle wrap, Contained boundary and None programmatic entry: {(pass ? "PASS" : "FAIL")}";
        return pass;
    }

    /// <summary>Runs the complete container scenario from the interactive command.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRunScenario(object sender, System.Windows.RoutedEventArgs args) => RunScenario();

    /// <summary>Demonstrates that None controls traversal entry rather than programmatic focus.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnFocusNoneChild(object sender, System.Windows.RoutedEventArgs args)
    {
        var accepted = NoneFirst.Focus();
        Status.Text = $"None skips group entry but permits programmatic child focus: {(accepted && NoneFirst.IsKeyboardFocused ? "PASS" : "FAIL")}";
    }
}
