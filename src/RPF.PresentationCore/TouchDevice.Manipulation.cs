// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TouchDevice.cs.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Promotes the touch events of a contact to a manipulation of the element that enables it.</summary>
public abstract partial class TouchDevice
{
    /// <summary>Finds the element above the contact that enables manipulation.</summary>
    /// <returns>The element, or null when no element enables it.</returns>
    private UIElement GetManipulatableElement()
    {
        var chain = _overChain;
        for (var index = 0; index < chain.Count; index++)
        {
            if (chain[index] is UIElement { IsManipulationEnabled: true } element)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>
    /// Promotes an unhandled touch event to the manipulation: a touch down captures the contact to the element that enables manipulation, getting the
    /// capture makes the device a manipulator of that element, a touch up releases the capture, and losing the capture removes the manipulator.
    /// </summary>
    /// <param name="routedEvent">The touch or capture event that was raised.</param>
    private void PromoteMainToManipulation(RoutedEvent routedEvent)
    {
        if (routedEvent == UIElement.TouchDownEvent)
        {
            // The capture lets the manipulation start; the contact may be in the middle of a move when a device delayed its promotion.
            var element = GetManipulatableElement();
            if (element is not null)
            {
                _ = Capture(element);
            }

            return;
        }

        if (routedEvent == UIElement.TouchUpEvent)
        {
            // The release of the capture lets the manipulation stop.
            if (PromotingToManipulation)
            {
                _ = Capture(null);
            }

            return;
        }

        if (routedEvent == UIElement.GotTouchCaptureEvent)
        {
            BeginManipulating();
            return;
        }

        if (routedEvent != UIElement.LostTouchCaptureEvent)
        {
            return;
        }

        EndManipulating();
    }

    /// <summary>Makes the device a manipulator of the element that captured it, when that element enables manipulation.</summary>
    private void BeginManipulating()
    {
        if (PromotingToManipulation || _captured is not UIElement { IsManipulationEnabled: true } element)
        {
            return;
        }

        _manipulatingElement = new(element);
        Manipulation.AddManipulator(element, this);
        PromotingToManipulation = true;
        OnManipulationStarted();
    }

    /// <summary>Removes the device as a manipulator when it lost the capture.</summary>
    private void EndManipulating()
    {
        if (!PromotingToManipulation || _manipulatingElement is null)
        {
            return;
        }

        var element = _manipulatingElement.Target as UIElement;
        _manipulatingElement = null;
        if (element is null)
        {
            return;
        }

        _ = Manipulation.TryRemoveManipulator(element, this);
        PromotingToManipulation = false;
    }
}

#nullable restore annotations
