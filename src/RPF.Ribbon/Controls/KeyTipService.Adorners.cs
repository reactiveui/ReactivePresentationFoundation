// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipService.cs.
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>Shows and hides the key tip of an element: an adorner with a key tip control over the element.</content>
public partial class KeyTipService
{
    /// <summary>
    /// Finds the adorner layer for the key tip of a visual. It is the nearest one, as for any adorner, except that the layer of a
    /// scroll viewer is passed over when the scroll viewer does not clip key tips.
    /// </summary>
    /// <param name="visual">The visual.</param>
    /// <param name="isScrollAdornerLayer">True when the layer belongs to a scroll viewer, which clips and scrolls the key tip.</param>
    /// <returns>The adorner layer; null when the visual is under none.</returns>
    private static AdornerLayer GetAdornerLayer(Visual visual, out bool isScrollAdornerLayer)
    {
        isScrollAdornerLayer = false;
        ScrollContentPresenter lastScrollContentPresenter = null;
        for (var parent = VisualTreeHelper.GetParent(visual) as Visual; parent is not null; parent = VisualTreeHelper.GetParent(parent) as Visual)
        {
            if (parent is AdornerDecorator adornerDecorator)
            {
                return adornerDecorator.AdornerLayer;
            }

            if (parent is ScrollContentPresenter scrollContentPresenter)
            {
                lastScrollContentPresenter = scrollContentPresenter;
            }

            if (parent is not ScrollViewer scrollViewer || lastScrollContentPresenter is null)
            {
                continue;
            }

            if (GetCanClipKeyTip(scrollViewer))
            {
                isScrollAdornerLayer = true;
                return lastScrollContentPresenter.AdornerLayer;
            }

            lastScrollContentPresenter = null;
        }

        return null;
    }

    /// <summary>Shows or hides the key tip of an element when its showing flag changes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="e">The change of the flag.</param>
    private static void OnShowingKeyTipChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue)
        {
            ShowKeyTip(element);
        }
        else
        {
            HideKeyTip(element);
        }
    }

    /// <summary>
    /// Shows the key tip of an element: the element is asked where to place it, and the key tip is added to the adorner layer. The flag
    /// is taken back for an element that is not visible, that asks for its key tip to be collapsed, or when key tip mode has ended.
    /// </summary>
    /// <param name="element">The element.</param>
    private static void ShowKeyTip(DependencyObject element)
    {
        if (RibbonHelper.GetContainingUIElement(element) is { Visibility: not Visibility.Visible })
        {
            element.SetValue(ShowingKeyTipProperty, false);
            return;
        }

        var activatingEventArgs = new ActivatingKeyTipEventArgs();
        (element as IInputElement)?.RaiseEvent(activatingEventArgs);

        // A handler may have dismissed the key tips.
        var current = Current;
        if (current.State == KeyTipState.None || activatingEventArgs.KeyTipVisibility == Visibility.Collapsed)
        {
            element.SetValue(ShowingKeyTipProperty, false);
            return;
        }

        if (activatingEventArgs.KeyTipVisibility == Visibility.Visible)
        {
            current.AddKeyTipAdorner(element, activatingEventArgs);
        }

        current._currentActiveKeyTipElements.Add(element);
    }

    /// <summary>Hides the key tip of an element: its adorner leaves the adorner layer and its key tip control is kept for the next key tip.</summary>
    /// <param name="element">The element.</param>
    private static void HideKeyTip(DependencyObject element)
    {
        if (element.GetValue(KeyTipAdornerHolderProperty) is UIElement adornedElement && element.GetValue(KeyTipAdornerProperty) is KeyTipAdorner adorner)
        {
            UnlinkKeyTipControlFromAdorner(adorner);
            GetAdornerLayer(adornedElement, out _)?.Remove(adorner);
        }

        element.ClearValue(KeyTipAdornerProperty);
        element.ClearValue(KeyTipAdornerHolderProperty);
    }

    /// <summary>Takes the showing flag of an element back, which hides its key tip.</summary>
    /// <param name="element">The element.</param>
    private static void HideKeyTipForElement(DependencyObject element) => element.ClearValue(ShowingKeyTipProperty);

    /// <summary>Gives an adorner a key tip control, one that was used before when there is one.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <param name="keyTipElement">The element the key tip belongs to.</param>
    private static void LinkKeyTipControlToAdorner(KeyTipAdorner adorner, DependencyObject keyTipElement)
    {
        var cache = Current._cachedKeyTipControls;
        KeyTipControl keyTipControl = null;
        if (cache is { Count: > 0 })
        {
            keyTipControl = cache[^1];
            cache.RemoveAt(cache.Count - 1);
        }

        adorner.LinkKeyTipControl(keyTipElement, keyTipControl ?? new());
    }

    /// <summary>Takes the key tip control of an adorner back and keeps it for the next key tip.</summary>
    /// <param name="adorner">The adorner.</param>
    private static void UnlinkKeyTipControlFromAdorner(KeyTipAdorner adorner)
    {
        var keyTipControl = adorner.KeyTipControl;
        adorner.UnlinkKeyTipControl();
        if (keyTipControl is null)
        {
            return;
        }

        (Current._cachedKeyTipControls ??= []).Add(keyTipControl);
    }

    /// <summary>Creates the adorner for the key tip of an element and adds it to the adorner layer of the element it is placed at.</summary>
    /// <param name="element">The element the key tip belongs to.</param>
    /// <param name="activatingEventArgs">The placement the element asked for.</param>
    private void AddKeyTipAdorner(DependencyObject element, ActivatingKeyTipEventArgs activatingEventArgs)
    {
        if (RibbonHelper.GetContainingUIElement(activatingEventArgs.PlacementTarget ?? element) is not { IsVisible: true } adornedElement ||
            GetAdornerLayer(adornedElement, out var isScrollAdornerLayer) is not { } adornerLayer)
        {
            return;
        }

        var adorner = new KeyTipAdorner(
            adornedElement,
            activatingEventArgs.PlacementTarget,
            activatingEventArgs.KeyTipHorizontalPlacement,
            activatingEventArgs.KeyTipVerticalPlacement,
            activatingEventArgs.KeyTipHorizontalOffset,
            activatingEventArgs.KeyTipVerticalOffset,
            activatingEventArgs.Handled ? null : activatingEventArgs.OwnerRibbonGroup);
        LinkKeyTipControlToAdorner(adorner, element);
        adornerLayer.Add(adorner);
        element.SetValue(KeyTipAdornerProperty, adorner);
        element.SetValue(KeyTipAdornerHolderProperty, adornedElement);

        // The key tips of a layer are moved inside its bounds later, unless a scroll viewer clips them anyway.
        if (isScrollAdornerLayer)
        {
            return;
        }

        EnqueueAdornerLayerForPlacementProcessing(adornerLayer);
    }

    /// <summary>Queues an adorner layer whose key tips are moved inside its bounds once they are laid out.</summary>
    /// <param name="adornerLayer">The adorner layer.</param>
    private void EnqueueAdornerLayerForPlacementProcessing(AdornerLayer adornerLayer)
    {
        if (!_placementProcessingAdornerLayers.Contains(adornerLayer))
        {
            _placementProcessingAdornerLayers.Add(adornerLayer);
        }

        if (_adornerLayerPlacementProcessingQueued)
        {
            return;
        }

        _adornerLayerPlacementProcessingQueued = true;
        _ = adornerLayer.Dispatcher.BeginInvoke(ProcessAdornerLayerPlacement, DispatcherPriority.Input);
    }

    /// <summary>Moves the key tips of the queued adorner layers inside the bounds of their layers.</summary>
    private void ProcessAdornerLayerPlacement()
    {
        foreach (var adornerLayer in _placementProcessingAdornerLayers)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(adornerLayer))
            {
                (child as KeyTipAdorner)?.NudgeIntoAdornerLayerBoundary(adornerLayer);
            }
        }

        _placementProcessingAdornerLayers.Clear();
        _adornerLayerPlacementProcessingQueued = false;
    }

    /// <summary>Shows the key tip of an element and the key tips of the elements it shows its key tips together with.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when the element or one of the others has a key tip.</returns>
    private bool ShowKeyTipForElement(DependencyObject element)
    {
        if (State == KeyTipState.None)
        {
            return false;
        }

        var shown = false;
        if (!string.IsNullOrEmpty(GetKeyTip(element)))
        {
            shown = true;
            element.SetValue(ShowingKeyTipProperty, true);
        }

        foreach (var siblingElement in GetCustomSiblingKeyTipElements(element) ?? [])
        {
            shown |= ShowKeyTipForElement(siblingElement);
        }

        return shown;
    }
}
