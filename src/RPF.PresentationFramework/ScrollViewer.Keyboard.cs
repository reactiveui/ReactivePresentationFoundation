// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Handles keyboard requests for the horizontal and vertical content endpoints.</summary>
public partial class ScrollViewer
{
    /// <summary>Routes Home and End to the same physical axes as WPF.</summary>
    /// <param name="e">The routed keyboard input.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || (TemplatedParent is Control control && control.HandlesScrolling))
        {
            return;
        }

        var modifiers = e.KeyboardDevice.Modifiers;
        if ((modifiers & ModifierKeys.Alt) != 0 || e.Key is not (Key.Home or Key.End))
        {
            return;
        }

        var vertical = (modifiers & ModifierKeys.Control) != 0;
        var end = e.Key == Key.End;
        if (vertical)
        {
            ScrollToVerticalOffset(end ? double.PositiveInfinity : 0);
        }
        else
        {
            ScrollToHorizontalOffset(end ? double.PositiveInfinity : 0);
        }

        e.Handled = true;
    }
}
