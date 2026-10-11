// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/MouseDevice.cs.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Finds the element that input goes to while an element holds the mouse capture, in each capture mode.</summary>
public abstract partial class MouseDevice
{
    /// <summary>The most parents that are followed from an element, which stops a cycle.</summary>
    private const int MaxInputDepth = 4096;

    /// <summary>Stores whether the element under the pointer was chosen because of a capture rather than by a hit test.</summary>
    private bool _overFromCapture;

    /// <summary>Gets whether the pointer is physically over the element that receives its input, which is false while a capture redirects input to the capture element.</summary>
    internal bool IsPhysicallyOver { get; private set; } = true;

    /// <summary>Checks whether an element is an element, or inside an element, that is given, following the parents that input events follow.</summary>
    /// <param name="ancestor">The element that may contain the other.</param>
    /// <param name="element">The element to look for.</param>
    /// <returns>Whether the element is the ancestor or below it, also across a popup or another window.</returns>
    internal static bool IsInputDescendantOrSelf(IInputElement ancestor, IInputElement element)
    {
        var current = element as DependencyObject;
        for (var depth = 0; current is not null && depth < MaxInputDepth; depth++)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = current switch
            {
                ContentElement content => content.InputParent,
                Visual visual => visual.InputParentVisual ?? (visual as UIElement)?.GetUIParentCore(),
                _ => null,
            };
        }

        return false;
    }

    /// <summary>Finds the element at a point that is enabled, or the first enabled element above the deepest one found.</summary>
    /// <param name="top">The top of the visual tree.</param>
    /// <param name="position">The position in the coordinates of the top of the visual tree.</param>
    /// <returns>The enabled element, or null when the point is over none.</returns>
    internal static IInputElement EnabledHit(UIElement top, Point position)
    {
        var current = top.InputHitTest(position) as DependencyObject;
        for (var depth = 0; current is not null && depth < MaxInputDepth; depth++)
        {
            if (current is UIElement { IsEnabled: true } or ContentElement { IsEnabled: true } or UIElement3D { IsEnabled: true })
            {
                return (IInputElement)current;
            }

            current = current switch
            {
                ContentElement content => content.InputParent,
                Visual visual => visual.InputParentVisual,
                _ => null,
            };
        }

        return null;
    }

    /// <summary>Finds the element the pointer is over while the mouse is captured, as the mouse device of WPF does for the capture mode.</summary>
    /// <param name="top">The top of the visual tree the pointer is in.</param>
    /// <param name="topPosition">The pointer position in the coordinates of the top of the visual tree.</param>
    /// <param name="physicallyOver">Whether the pointer is over the returned element, instead of the capture redirecting input to it.</param>
    /// <returns>With element capture the capture element; with sub tree capture the enabled element under the pointer inside the sub tree, otherwise the capture element.</returns>
    internal IInputElement ResolveCapturedOver(UIElement top, Point topPosition, out bool physicallyOver)
    {
        var captured = _captured;
        var hit = EnabledHit(top, topPosition);
        if (CaptureMode == CaptureMode.SubTree)
        {
            physicallyOver = hit is not null && IsInputDescendantOrSelf(captured, hit);
            return physicallyOver ? hit : captured;
        }

        physicallyOver = ReferenceEquals(hit, captured);
        return captured;
    }

    /// <summary>Moves the mouse over state to the element the capture redirects input to, at the last position of the pointer.</summary>
    /// <param name="root">The top of the visual tree the pointer was last in.</param>
    private void SynchronizeCapturedOver(UIElement root)
    {
        var over = ResolveCapturedOver(root, _rootPosition, out var physicallyOver);
        IsPhysicallyOver = physicallyOver;
        _overFromCapture = true;
        _target = over;
        if (ReferenceEquals(over, _directlyOver))
        {
            return;
        }

        var previous = _directlyOver;
        LastSource = root;
        LastLocalPosition = _rootPosition;
        _directlyOver = over;
        _cursorTarget = null;
        RaiseHoverChange(previous, over);
    }

    /// <summary>Moves the mouse over state off the capture element to the element under the pointer, after the capture ended.</summary>
    /// <param name="root">The top of the visual tree the pointer was last in.</param>
    private void SynchronizeReleasedOver(UIElement root)
    {
        var physicallyOver = IsPhysicallyOver;
        _overFromCapture = false;
        IsPhysicallyOver = true;
        if (physicallyOver)
        {
            // The pointer was over the element input went to, so it still is.
            return;
        }

        var over = EnabledHit(root, _rootPosition);
        _target = over;
        if (ReferenceEquals(over, _directlyOver))
        {
            return;
        }

        var previous = _directlyOver;
        LastSource = root;
        LastLocalPosition = _rootPosition;
        _directlyOver = over;
        _cursorTarget = null;
        RaiseHoverChange(previous, over);
    }
}

#nullable restore annotations
