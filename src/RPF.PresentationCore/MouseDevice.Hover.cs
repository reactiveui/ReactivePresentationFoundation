// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Tracks the mouse over state of the elements under the pointer, which are visual elements and the content elements of text hosts.</summary>
public abstract partial class MouseDevice
{
    /// <summary>Gets whether the pointer is over a content element.</summary>
    internal bool IsOverContent => _directlyOver is ContentElement;

    /// <summary>Ends the mouse over state of the elements under the pointer when the pointer left the visual tree of a window.</summary>
    /// <param name="root">The top of the visual tree of the window the pointer left.</param>
    internal void PointerLeft(Visual root)
    {
        if (_directlyOver is null || _captured is not null || !ReferenceEquals(_hoverRoot, MouseGeometry.TopVisual(root)))
        {
            return;
        }

        var previous = _directlyOver;
        _directlyOver = null;
        _cursorTarget = null;
        RaiseHoverChange(previous, null);
    }

    /// <summary>Asks the elements under the pointer again when the content element it is over is no longer in the tree it was found in.</summary>
    internal void ContentTreeChanged()
    {
        if (_directlyOver is not ContentElement over || IsInHoverTree(over))
        {
            return;
        }

        SynchronizeOver();
    }

    /// <summary>Queues one hit test of the position of a pointer that is over a window, to run after layout moved content under it.</summary>
    internal void PostSynchronize()
    {
        if (_synchronizePosted || _directlyOver is null || _hoverRoot is not UIElement root)
        {
            return;
        }

        _synchronizePosted = true;
        _ = root.Dispatcher.BeginInvoke(Threading.DispatcherPriority.Input, _runPostedSynchronize ??= RunPostedSynchronize);
    }

    /// <summary>Publishes whether the pointer is directly over an element.</summary>
    /// <param name="element">The element, or null.</param>
    /// <param name="value">Whether the pointer is directly over the element.</param>
    private static void SetDirectlyOver(IInputElement element, bool value)
    {
        if (element is UIElement visual)
        {
            visual.SetMouseDirectlyOver(value);
        }
        else if (element is ContentElement content)
        {
            content.SetMouseDirectlyOver(value);
        }
    }

    /// <summary>Publishes whether the pointer is over an element or an element inside it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether the pointer is over the element.</param>
    private static void SetOver(DependencyObject element, bool value)
    {
        if (element is UIElement visual)
        {
            visual.SetMouseOver(value);
        }
        else if (element is ContentElement content)
        {
            content.SetMouseOver(value);
        }
    }

    /// <summary>
    /// Finds the element under the last position of the pointer again and moves the mouse over state to it, when a content element is
    /// involved: the pointer was over one, or is over one now. While an element has captured the mouse, the element the capture redirects input to is the one the pointer is over.
    /// </summary>
    private void SynchronizeOver()
    {
        if (_hoverRoot is not UIElement root)
        {
            return;
        }

        if (_captured is not null)
        {
            SynchronizeCapturedOver(root);
            return;
        }

        if (_overFromCapture)
        {
            SynchronizeReleasedOver(root);
            return;
        }

        var hit = root.InputHitTest(_rootPosition);
        if (ReferenceEquals(hit, _directlyOver) || (hit is not ContentElement && _directlyOver is not ContentElement))
        {
            return;
        }

        var previous = _directlyOver;
        LastSource = root;
        LastLocalPosition = _rootPosition;
        _directlyOver = hit;
        _target = hit;
        _cursorTarget = null;
        RaiseHoverChange(previous, hit);
    }

    /// <summary>Checks whether an element is still in the visual tree the pointer was found in.</summary>
    /// <param name="element">The element the pointer is over.</param>
    /// <returns>Whether the chain of the element ends at the top of that tree.</returns>
    private bool IsInHoverTree(IInputElement element)
    {
        var chain = MouseGeometry.HoverChain(element);
        for (var index = chain.Count - 1; index >= 0; index--)
        {
            if (chain[index] is UIElement visual)
            {
                return ReferenceEquals(MouseGeometry.TopVisual(visual), _hoverRoot);
            }
        }

        return false;
    }

    /// <summary>Raises mouse leave on the elements the pointer left and mouse enter on the elements it entered.</summary>
    /// <param name="previous">The element previously under the pointer, or null.</param>
    /// <param name="current">The element now under the pointer, or null.</param>
    private void RaiseHoverChange(IInputElement previous, IInputElement current)
    {
        SetDirectlyOver(previous, false);
        SetDirectlyOver(current, true);

        // The chain recorded when the pointer entered the previous element, which stays complete when that element left the tree since.
        var previousChain = _hoverChain;
        var currentChain = current is null ? [] : MouseGeometry.HoverChain(current);
        _hoverChain = currentChain;
        for (var index = 0; index < previousChain.Count; index++)
        {
            if (!currentChain.Contains(previousChain[index]))
            {
                SetOver(previousChain[index], false);
                RaiseHoverEvent(previousChain[index], Mouse.MouseLeaveEvent);
            }
        }

        for (var index = currentChain.Count - 1; index >= 0; index--)
        {
            if (!previousChain.Contains(currentChain[index]))
            {
                SetOver(currentChain[index], true);
                RaiseHoverEvent(currentChain[index], Mouse.MouseEnterEvent);
            }
        }
    }

    /// <summary>Runs the queued hit test of the position of the pointer.</summary>
    private void RunPostedSynchronize()
    {
        _synchronizePosted = false;
        SynchronizeOver();
    }
}

#nullable restore annotations
