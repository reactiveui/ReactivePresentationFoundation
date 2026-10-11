// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Access key handling of <see cref="GroupBox"/>, ported from WPF.</summary>
public partial class GroupBox
{
    /// <summary>Moves focus to the first element inside the group box when its access key is pressed.</summary>
    /// <param name="e">The access key event.</param>
    protected override void OnAccessKey(AccessKeyEventArgs e) => _ = MoveFocus(new(FocusNavigationDirection.First));

    /// <summary>Makes the group box the target of an access key registered in its header, unless an element below claimed it.</summary>
    /// <param name="sender">The group box.</param>
    /// <param name="e">The access key query.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (e.Handled || e.Scope is not null || e.Target is not null)
        {
            return;
        }

        e.Target = (GroupBox)sender;
    }
}
