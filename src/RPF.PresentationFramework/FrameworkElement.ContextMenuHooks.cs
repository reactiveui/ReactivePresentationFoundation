// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows;

/// <summary>Holds the context menu hooks that a framework element exposes to its derived classes.</summary>
public partial class FrameworkElement
{
    /// <summary>Called when the context menu of the element opens.</summary>
    /// <param name="e">The context menu event.</param>
    protected virtual void OnContextMenuOpening(ContextMenuEventArgs e)
    {
    }

    /// <summary>Called when the context menu of the element closes.</summary>
    /// <param name="e">The context menu event.</param>
    protected virtual void OnContextMenuClosing(ContextMenuEventArgs e)
    {
    }
}
