// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;

namespace System.Windows.Controls;

/// <summary>Provides the base class for the views a <see cref="ListView"/> can present.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1496", Justification = "WPF declares ViewBase abstract with only virtual members.")]
public abstract class ViewBase : DependencyObject
{
    /// <summary>Stores the owner that supplies the inheritance context.</summary>
    private DependencyObject? _inheritanceContext;

    /// <inheritdoc/>
    internal override DependencyObject? InheritanceContext => _inheritanceContext;

    /// <summary>Gets or sets a value indicating whether a <see cref="ListView"/> currently uses this view.</summary>
    internal bool IsUsed { get; set; }

    /// <summary>Gets the default style key of the <see cref="ListView"/> that hosts this view.</summary>
    protected internal virtual object DefaultStyleKey => typeof(ListBox);

    /// <summary>Gets the default style key of the <see cref="ListViewItem"/> containers of this view.</summary>
    protected internal virtual object ItemContainerDefaultStyleKey => typeof(ListBoxItem);

    /// <inheritdoc/>
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        if (ReferenceEquals(_inheritanceContext, context))
        {
            return;
        }

        _inheritanceContext = context;
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <inheritdoc/>
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        if (!ReferenceEquals(_inheritanceContext, context))
        {
            return;
        }

        _inheritanceContext = null;
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <summary>Prepares a container for the item it presents.</summary>
    /// <param name="item">The container to prepare.</param>
    protected internal virtual void PrepareItem(ListViewItem item)
    {
    }

    /// <summary>Removes the view-specific state from a container.</summary>
    /// <param name="item">The container to clear.</param>
    protected internal virtual void ClearItem(ListViewItem item)
    {
    }

    /// <summary>Creates the automation peer that represents this view.</summary>
    /// <param name="parent">The list view that hosts the view.</param>
    /// <returns>The view peer, or null when the view has none.</returns>
    protected internal virtual IViewAutomationPeer? GetAutomationPeer(ListView parent) => null;
}
