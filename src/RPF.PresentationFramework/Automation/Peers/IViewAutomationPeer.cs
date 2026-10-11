// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Defines the automation behavior a <see cref="ViewBase"/> contributes to its list view peer.</summary>
public interface IViewAutomationPeer
{
    /// <summary>Gets the control type the view reports for the list view.</summary>
    /// <returns>The control type.</returns>
    AutomationControlType GetAutomationControlType();

    /// <summary>Gets the pattern provider the view supports.</summary>
    /// <param name="patternInterface">The requested pattern.</param>
    /// <returns>The provider, or null when the view does not support it.</returns>
    object? GetPattern(PatternInterface patternInterface);

    /// <summary>Gets the child peers, including the ones the view adds.</summary>
    /// <param name="children">The item peers collected by the list view.</param>
    /// <returns>The complete child list.</returns>
    List<AutomationPeer> GetChildren(List<AutomationPeer> children);

    /// <summary>Creates the peer for an item of the list view.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The item peer.</returns>
    ItemAutomationPeer? CreateItemAutomationPeer(object item);

    /// <summary>Notifies the view that the items of the list view changed.</summary>
    /// <param name="e">The change description.</param>
    void ItemsChanged(NotifyCollectionChangedEventArgs e);

    /// <summary>Notifies the view that it was removed from its list view.</summary>
    void ViewDetached();
}
