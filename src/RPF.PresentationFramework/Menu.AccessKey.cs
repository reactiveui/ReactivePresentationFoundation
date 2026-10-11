// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Access key handling of <see cref="Menu"/>, ported from WPF.</summary>
public partial class Menu
{
    /// <summary>Makes the menu the scope of the access keys of its items unless Alt is held, so typing outside menu mode does not open it.</summary>
    /// <param name="sender">The menu.</param>
    /// <param name="e">The access key query.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt))
        {
            return;
        }

        e.Scope = sender;
        e.Handled = true;
    }
}
