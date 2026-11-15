// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonQuickAccessToolBarPanel.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>
/// The items host of the quick access toolbar. It shows the controls side by side as long as they fit, and moves the ones that do not fit to
/// the overflow panel of the toolbar, which shows them in a popup.
/// </summary>
public class RibbonQuickAccessToolBarPanel : VirtualizingPanel
{
    /// <summary>Gets the toolbar whose items the panel hosts.</summary>
    private RibbonQuickAccessToolBar QAT => ItemsControl.GetItemsOwner(this) as RibbonQuickAccessToolBar;

    /// <summary>Brings the controls that were moved to the overflow panel back to the end of this panel.</summary>
    /// <remarks>
    /// The items control generates every container into its host and reconciles that host whenever its items or their presentation change, which
    /// needs every container to be a child of the host. The controls are moved to the overflow panel again by the next measure pass.
    /// </remarks>
    internal void ReclaimOverflowChildren()
    {
        var overflowPanel = QAT?.OverflowPanel;
        if (overflowPanel is null)
        {
            return;
        }

        while (overflowPanel.Children.Count > 0)
        {
            var child = overflowPanel.Children[0];
            overflowPanel.Children.RemoveAt(0);
            RibbonQuickAccessToolBar.SetIsOverflowItem(child, false);
            AddInternalChild(child);
        }
    }

    /// <summary>Takes the controls back that are in the overflow panel, as the controls of the items control are reconciled with its items.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="args">The change.</param>
    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);
        ReclaimOverflowChildren();
    }

    /// <summary>
    /// Measures the controls in order, each without a limit of width, until one does not fit; that one and the controls after it are moved to the
    /// overflow panel, which also takes over the controls that fit again when there is room.
    /// </summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var qat = QAT;
        var overflowPanel = qat?.OverflowPanel;
        var generatedChildren = GetGeneratedChildren(overflowPanel);
        var children = InternalChildren;
        var panelDesiredSize = default(Size);
        var sendToOverflow = false;
        var overflowIndex = 0;
        for (var i = 0; i < generatedChildren.Count; i++)
        {
            var generatedChild = generatedChildren[i];
            if (!sendToOverflow)
            {
                MoveBackToPanel(i, generatedChild, overflowPanel);
                generatedChild.Measure(new(double.PositiveInfinity, availableSize.Height));
                var childDesiredSize = generatedChild.DesiredSize;
                var newExtent = panelDesiredSize.Width + childDesiredSize.Width;

                // A toolbar without overflow panel has no place to send a control to, so the control stays in this panel.
                if (overflowPanel is not null && DoubleUtil.GreaterThan(newExtent, availableSize.Width))
                {
                    sendToOverflow = true;
                    RemoveInternalChildRange(i, children.Count - i);
                }
                else
                {
                    panelDesiredSize.Width = newExtent;
                    panelDesiredSize.Height = Math.Max(panelDesiredSize.Height, childDesiredSize.Height);
                }
            }

            if (sendToOverflow)
            {
                MoveToOverflow(overflowPanel, overflowIndex, generatedChild);
                overflowIndex++;
            }
        }

        UpdateOverflowState(qat, sendToOverflow);
        return panelDesiredSize;
    }

    /// <summary>Arranges the controls side by side, each with its desired width and at least the height of the panel.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size the panel uses.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = InternalChildren;
        var childRect = new Rect(finalSize);
        var previousChildSize = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            childRect.X += previousChildSize;
            previousChildSize = child.DesiredSize.Width;
            childRect.Width = previousChildSize;
            childRect.Height = Math.Max(finalSize.Height, child.DesiredSize.Height);
            child.Arrange(childRect);
        }

        return finalSize;
    }

    /// <summary>Puts a control into the overflow panel at an index when it is not there yet.</summary>
    /// <param name="overflowPanel">The overflow panel.</param>
    /// <param name="index">The index in the overflow panel.</param>
    /// <param name="child">The control.</param>
    private static void MoveToOverflow(RibbonQuickAccessToolBarOverflowPanel overflowPanel, int index, UIElement child)
    {
        if (overflowPanel.Children.Count == index || !ReferenceEquals(overflowPanel.Children[index], child))
        {
            overflowPanel.Children.Insert(index, child);
        }

        RibbonQuickAccessToolBar.SetIsOverflowItem(child, true);
    }

    /// <summary>
    /// Lists the controls of the items in order. The controls that fit are the children of this panel and the others are the children of the
    /// overflow panel, which always take the end of the order.
    /// </summary>
    /// <param name="overflowPanel">The overflow panel, or null.</param>
    /// <returns>The controls.</returns>
    private List<UIElement> GetGeneratedChildren(RibbonQuickAccessToolBarOverflowPanel overflowPanel)
    {
        var result = new List<UIElement>(InternalChildren.Count + (overflowPanel?.Children.Count ?? 0));
        foreach (UIElement child in InternalChildren)
        {
            result.Add(child);
        }

        if (overflowPanel is null)
        {
            return result;
        }

        foreach (UIElement child in overflowPanel.Children)
        {
            result.Add(child);
        }

        return result;
    }

    /// <summary>Puts a control into this panel at an index when it is not there yet, taking it from the overflow panel.</summary>
    /// <param name="index">The index in this panel.</param>
    /// <param name="child">The control.</param>
    /// <param name="overflowPanel">The overflow panel, or null.</param>
    private void MoveBackToPanel(int index, UIElement child, RibbonQuickAccessToolBarOverflowPanel overflowPanel)
    {
        if (index < InternalChildren.Count && ReferenceEquals(InternalChildren[index], child))
        {
            return;
        }

        if (overflowPanel is { Children.Count: > 0 } && ReferenceEquals(overflowPanel.Children[0], child))
        {
            overflowPanel.Children.RemoveAt(0);
            RibbonQuickAccessToolBar.SetIsOverflowItem(child, false);
        }

        InsertInternalChild(index, child);
    }

    /// <summary>Tells the toolbar whether controls are in the overflow panel, and lays the overflow panel out again.</summary>
    /// <param name="qat">The toolbar, or null.</param>
    /// <param name="hasOverflow">Whether a control was sent to the overflow panel.</param>
    private void UpdateOverflowState(RibbonQuickAccessToolBar qat, bool hasOverflow)
    {
        if (qat is null)
        {
            return;
        }

        if (qat.HasOverflowItems != hasOverflow)
        {
            qat.HasOverflowItems = hasOverflow;

            // The grid that holds the overflow button is in its measure pass, so it does not measure again by itself.
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => (VisualTreeHelper.GetParent(this) as UIElement)?.InvalidateMeasure());
        }

        if (!hasOverflow)
        {
            return;
        }

        qat.OverflowPanel?.InvalidateMeasure();
    }
}
