// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Access key handling of <see cref="TabItem"/>, ported from WPF.</summary>
public partial class TabItem
{
    /// <summary>Selects the tab by focusing its header when its access key is pressed.</summary>
    /// <param name="e">The access key event.</param>
    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        if (Focus() || !IsEnabled || Owner?.IsEnabled == false)
        {
            return;
        }

        SetCurrentValue(IsSelectedProperty, true);
    }

    /// <summary>
    /// Makes the tab the target of an access key in its header, and makes a tab that is not selected the scope of the access keys of its
    /// content, so they are not invoked while the content is hidden.
    /// </summary>
    /// <param name="sender">The tab.</param>
    /// <param name="e">The access key query.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (e.Handled || e.Scope is not null)
        {
            return;
        }

        var tabItem = (TabItem)sender;
        if (e.Target is null)
        {
            e.Target = tabItem;
        }
        else if (!tabItem.IsSelected)
        {
            e.Scope = tabItem;
            e.Handled = true;
        }
    }
}
