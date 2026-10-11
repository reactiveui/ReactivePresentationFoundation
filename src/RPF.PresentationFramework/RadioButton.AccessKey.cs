// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Access key handling of <see cref="RadioButton"/>, ported from WPF.</summary>
public partial class RadioButton
{
    /// <summary>Focuses the radio button and then checks it when its access key is pressed.</summary>
    /// <param name="e">The access key event.</param>
    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        if (!IsKeyboardFocused)
        {
            _ = Focus();
        }

        base.OnAccessKey(e);
    }
}
