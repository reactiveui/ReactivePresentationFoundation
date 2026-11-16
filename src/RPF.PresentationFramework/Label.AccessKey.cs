// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Access key handling of <see cref="Label"/>, ported from WPF.</summary>
public partial class Label
{
    /// <summary>Makes the <see cref="Target"/> of the label the target of an access key registered inside it.</summary>
    /// <param name="sender">The label.</param>
    /// <param name="e">The access key query.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        var label = (Label)sender;
        if (e.Handled || e.Scope is not null || (e.Target is not null && !ReferenceEquals(e.Target, label)))
        {
            return;
        }

        e.Target = label.Target;
    }
}
