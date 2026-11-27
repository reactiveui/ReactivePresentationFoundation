// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/MenuBase.cs.
using System.Windows.Input;
namespace System.Windows.Controls.Primitives;

/// <summary>Mouse capture of <see cref="MenuBase"/>: menu mode keeps all mouse input below the menu, and input outside it closes the menu.</summary>
public abstract partial class MenuBase
{
    /// <summary>The most parents that are followed from an element, which stops a cycle.</summary>
    private const int MaxParentDepth = 4096;

    /// <summary>Registers the mouse capture handlers of every menu.</summary>
    static MenuBase()
    {
        EventManager.RegisterClassHandler(typeof(MenuBase), Mouse.LostMouseCaptureEvent, new MouseEventHandler(OnLostMouseCapture));
        EventManager.RegisterClassHandler(typeof(MenuBase), Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        EventManager.RegisterClassHandler(typeof(MenuBase), Mouse.PreviewMouseUpOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
    }

    /// <summary>Gets whether the menu holds the mouse capture.</summary>
    internal bool HasCapture => ReferenceEquals(Mouse.Captured, this);

    /// <summary>Gets or sets whether the next release of the left button does not close the menu, because the button was down when the menu opened.</summary>
    internal bool IgnoreNextLeftRelease { get; set; }

    /// <summary>Gets or sets whether the next release of the right button does not close the menu, because the button was down when the menu opened.</summary>
    internal bool IgnoreNextRightRelease { get; set; }

    /// <summary>Determines whether an element is below another one, also across popups, which are found through their logical parent or placement target.</summary>
    /// <param name="reference">The element that may contain the node.</param>
    /// <param name="node">The element to look for.</param>
    /// <returns>Whether the node is the reference or below it.</returns>
    internal static bool IsDescendant(DependencyObject? reference, DependencyObject? node)
    {
        var current = node;
        for (var depth = 0; current is not null && depth < MaxParentDepth; depth++)
        {
            if (ReferenceEquals(current, reference))
            {
                return true;
            }

            current = ParentOf(current);
        }

        return false;
    }

    /// <summary>Finds the parent of an element: the visual parent, otherwise the logical parent, and for a popup that has neither its placement target.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The parent, or null.</returns>
    private static DependencyObject? ParentOf(DependencyObject element)
    {
        if (element is Visual { ParentVisual: { } visualParent })
        {
            return visualParent;
        }

        var logical = LogicalTreeHelper.GetParent(element);
        return logical ?? (element as Popup)?.PlacementTarget;
    }

    /// <summary>Forwards an input outside the captured menu to the menu.</summary>
    /// <param name="sender">The menu.</param>
    /// <param name="e">The button event.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e) => ((MenuBase)sender).OnClickThrough(e);

    /// <summary>Takes the capture back for a menu when a part of it gave the capture up, and leaves menu mode when the capture moves out of the menu.</summary>
    /// <param name="sender">The menu.</param>
    /// <param name="e">The capture event.</param>
    private static void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var menu = (MenuBase)sender;
        if (ReferenceEquals(Mouse.Captured, menu))
        {
            return;
        }

        if (ReferenceEquals(e.OriginalSource, menu))
        {
            // The menu lost the capture: leave menu mode unless the capture is below the menu now.
            if (Mouse.Captured is null || !IsDescendant(menu, Mouse.Captured as DependencyObject))
            {
                menu.IsMenuMode = false;
            }

            return;
        }

        if (!IsDescendant(menu, e.OriginalSource as DependencyObject))
        {
            menu.IsMenuMode = false;
            return;
        }

        // A part of the menu gave the capture up: take it, so that another control can borrow the capture and give it back.
        if (!menu.IsMenuMode || Mouse.Captured is not null)
        {
            return;
        }

        _ = Mouse.Capture(menu, CaptureMode.SubTree);
        e.Handled = true;
    }

    /// <summary>Leaves menu mode when a mouse button is pressed or released outside the menu.</summary>
    /// <param name="e">The button event.</param>
    private void OnClickThrough(MouseButtonEventArgs e)
    {
        if (e.ChangedButton is not (MouseButton.Left or MouseButton.Right) || !HasCapture)
        {
            return;
        }

        if (e.ButtonState == MouseButtonState.Released && IgnoreRelease(e.ChangedButton))
        {
            return;
        }

        IsMenuMode = false;
    }

    /// <summary>Consumes the request to ignore the next release of a button.</summary>
    /// <param name="button">The released button.</param>
    /// <returns>Whether the release is ignored.</returns>
    private bool IgnoreRelease(MouseButton button)
    {
        if (button == MouseButton.Left && IgnoreNextLeftRelease)
        {
            IgnoreNextLeftRelease = false;
            return true;
        }

        if (button != MouseButton.Right || !IgnoreNextRightRelease)
        {
            return false;
        }

        IgnoreNextRightRelease = false;
        return true;
    }

    /// <summary>Takes the mouse capture for menu mode, so that all mouse input stays below the menu.</summary>
    /// <returns>Whether the capture is held by the menu or by an element below it.</returns>
    private bool TakeMenuCapture() => IsDescendant(this, Mouse.Captured as DependencyObject) || Mouse.Capture(this, CaptureMode.SubTree);

    /// <summary>Releases the mouse capture of the menu.</summary>
    private void ReleaseMenuCapture()
    {
        if (!HasCapture)
        {
            return;
        }

        _ = Mouse.Capture(null);
    }
}
