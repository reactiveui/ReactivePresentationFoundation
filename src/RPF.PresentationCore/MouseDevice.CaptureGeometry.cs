// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Resolves the source and eligibility of a provider's capture owner.</summary>
public abstract partial class MouseDevice
{
    /// <summary>Retains capture-within ownership across both the content tree and the three-dimensional viewport bridge.</summary>
    /// <param name="owner">The capture owner.</param>
    /// <returns>The input ancestors whose capture-within flags are published.</returns>
    private static List<DependencyObject> ProviderCaptureChain(IInputElement owner)
    {
        if (owner is not UIElement3D visual3D)
        {
            return CaptureChain(owner);
        }

        List<DependencyObject> chain = [];
        for (DependencyObject current = visual3D; current is not null; current = Media.Media3D.SceneTree.Parent(current))
        {
            if (current is UIElement3D or UIElement)
            {
                chain.Add(current);
            }
        }

        return chain;
    }

    /// <summary>Publishes capture-within state for a supported input ancestor.</summary>
    /// <param name="ancestor">The input ancestor.</param>
    /// <param name="value">Whether capture is inside it.</param>
    private static void SetProviderCaptureWithin(DependencyObject ancestor, bool value)
    {
        if (ancestor is UIElement3D)
        {
            ancestor.SetValue(UIElement.IsMouseCaptureWithinPropertyKey, value);
            return;
        }

        SetCaptureWithin(ancestor, value);
    }

    /// <summary>Checks acquisition eligibility; WPF checks hit-test visibility during queued reevaluation.</summary>
    /// <param name="element">The proposed owner.</param>
    /// <returns>Whether its kind, visibility and enabled state permit acquisition.</returns>
    private static bool CanAcquireProviderCapture(IInputElement element) => element switch
    {
        UIElement visual => visual.IsVisible && visual.IsEnabled,
        ContentElement content => content.IsEnabled,
        UIElement3D visual => visual.IsVisible && visual.IsEnabled,
        _ => false,
    };

    /// <summary>Finds the visual that connects an input owner to its presentation source.</summary>
    /// <param name="element">The capture owner.</param>
    /// <returns>The containing visual, or null for a disconnected content owner.</returns>
    private static Visual ContainingCaptureVisual(IInputElement element)
    {
        if (element is UIElement visual)
        {
            return visual;
        }

        if (element is ContentElement content)
        {
            return MouseGeometry.ContentHost(content);
        }

        if (element is not UIElement3D visual3D)
        {
            return null;
        }

        DependencyObject current = visual3D;
        while (current is Media.Media3D.Visual3D)
        {
            current = VisualTreeHelper.GetParent(current);
        }

        return current as Visual;
    }
}
#nullable restore annotations
