// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;

namespace SelectorCompositionSample;

/// <summary>Provides reusable, stateless checks for the selector composition scenario.</summary>
internal static class SelectorScenarioChecks
{
    /// <summary>Creates routed keyboard input using each backend's public event constructor.</summary>
    /// <param name="target">The focused route origin.</param>
    /// <param name="key">The navigation key.</param>
    /// <returns>Whether a control handled the event.</returns>
    internal static bool SendKey(UIElement target, Key key)
    {
        _ = Keyboard.Focus(target);
#if RPF_PORTABLE
        var args = new KeyEventArgs(key);
#else
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(target)!, Environment.TickCount, key);
#endif
        args.RoutedEvent = Keyboard.KeyDownEvent;
        target.RaiseEvent(args);
        return args.Handled;
    }

    /// <summary>Checks that captured binding objects remain identical after all interactions.</summary>
    /// <param name="expected">The original expressions.</param>
    /// <param name="actual">The expressions after interaction.</param>
    /// <returns>Whether every binding expression was retained.</returns>
    internal static bool BindingsRetained(BindingExpression?[] expected, BindingExpression?[] actual)
    {
        if (expected.Length != actual.Length)
        {
            return false;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            if (expected[index] is null || !ReferenceEquals(expected[index], actual[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether every recorded semantic check passed.</summary>
    /// <param name="checks">The recorded checks.</param>
    /// <returns>Whether every check passed.</returns>
    internal static bool AllPassed(IReadOnlyList<(string Name, bool Passed)> checks)
    {
        foreach (var check in checks)
        {
            if (!check.Passed)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Builds the deterministic human-readable scenario receipt.</summary>
    /// <param name="name">The workspace name.</param>
    /// <param name="passed">Whether the workspace passed.</param>
    /// <param name="checks">The recorded checks.</param>
    /// <returns>The formatted receipt.</returns>
    internal static string BuildReceipt(string name, bool passed, IReadOnlyList<(string Name, bool Passed)> checks)
    {
        var builder = new StringBuilder($"{name}={(passed ? "PASS" : "FAIL")}");
        foreach (var check in checks)
        {
            _ = builder.Append("; ").Append(check.Name).Append('=').Append(check.Passed ? "True" : "False");
        }

        return builder.ToString();
    }

    /// <summary>Checks one selector's item identity and index.</summary>
    /// <param name="selector">The selector to inspect.</param>
    /// <param name="entry">The required selected item.</param>
    /// <param name="index">The required index.</param>
    /// <returns>Whether both selected projections agree.</returns>
    internal static bool SelectorMatches(Selector selector, SelectionEntry entry, int index) =>
        ReferenceEquals(selector.SelectedItem, entry) && selector.SelectedIndex == index;

    /// <summary>Checks the selected duplicate occurrence and item identity.</summary>
    /// <param name="combo">The repeated-data selector.</param>
    /// <param name="repeated">The repeated object instance.</param>
    /// <param name="index">The selected occurrence index.</param>
    /// <returns>Whether both projections identify the intended occurrence.</returns>
    internal static bool DuplicateMatches(ComboBox combo, SelectionEntry repeated, int index) =>
        combo.SelectedIndex == index && ReferenceEquals(combo.SelectedItem, repeated);
}
