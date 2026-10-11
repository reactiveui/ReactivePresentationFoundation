// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls.Primitives;

/// <summary>Pressed-state notification hook of <see cref="ButtonBase"/>.</summary>
public partial class ButtonBase
{
    /// <summary>Called when the <see cref="IsPressed"/> property changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        // Derived controls observe the pressed state; the base control only renders it.
    }
}
