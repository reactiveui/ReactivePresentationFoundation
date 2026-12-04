// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Documents;

namespace System.Windows.Input;

/// <summary>Shows the focus visual of the focused element as an adorner in the adorner layer above it.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>The adorner that draws the focus visual that is shown, or null.</summary>
    private FocusVisualAdorner? _focusVisualAdorner;

    /// <summary>Shows the focus visual again with the new style when the style of the element that shows it changed.</summary>
    /// <param name="owner">The element or content element whose focus visual style changed.</param>
    internal static void OnFocusVisualStyleChanged(DependencyObject owner)
    {
        (owner as FrameworkElement)?.InvalidateVisual();
        if (_current is { } navigation && IsFocusVisualShown(owner))
        {
            navigation.ShowFocusVisual(owner);
        }
    }

    /// <summary>Removes the adorner of the focus visual from its layer.</summary>
    private void RemoveFocusVisualAdorner()
    {
        if (_focusVisualAdorner is not { } adorner)
        {
            return;
        }

        _focusVisualAdorner = null;
        (VisualTreeHelper.GetParent(adorner) as AdornerLayer)?.Remove(adorner);
    }

    /// <summary>Adorns an element with its focus visual, when an adorner layer is above it and its style is not null.</summary>
    /// <param name="element">The element.</param>
    private void AddFocusVisualAdorner(FrameworkElement element)
    {
        if (AdornerLayer.GetAdornerLayer(element) is not { } layer || element.ResolveFocusVisualStyle() is not { } style)
        {
            return;
        }

        _focusVisualAdorner = new(element, style);
        layer.Add(_focusVisualAdorner);
    }

    /// <summary>Adorns the host of a content element with its focus visual over the rectangles of the element, when an adorner layer is above the host.</summary>
    /// <param name="element">The content element.</param>
    private void AddFocusVisualAdorner(FrameworkContentElement element)
    {
        if (FindContentHost(element) is not { } host || host is not UIElement hostElement ||
            AdornerLayer.GetAdornerLayer(hostElement) is not { } layer || element.ResolveFocusVisualStyle() is not { } style)
        {
            return;
        }

        _focusVisualAdorner = new(element, hostElement, host, style);
        layer.Add(_focusVisualAdorner);
    }
}
