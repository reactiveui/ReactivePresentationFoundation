// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Access key handling of <see cref="ButtonBase"/>, ported from WPF.</summary>
public abstract partial class ButtonBase
{
    /// <summary>Clicks the button when its access key is pressed, or focuses it when other elements share the key.</summary>
    /// <param name="e">The access key event.</param>
    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.IsMultiple)
        {
            base.OnAccessKey(e);
            return;
        }

        OnClick();
    }

    /// <summary>Makes the button the target of an access key registered inside it, unless an element below already claimed it.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The access key query.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (e.Handled || e.Scope is not null || e.Target is not null)
        {
            return;
        }

        e.Target = (UIElement)sender;
    }
}
