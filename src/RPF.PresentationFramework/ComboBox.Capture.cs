// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ComboBox.cs.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Mouse capture of <see cref="ComboBox"/>: an open drop-down captures the mouse for the sub tree of the combo box, and input outside it closes the drop-down.</summary>
public partial class ComboBox
{
    /// <summary>Whether the combo box is giving up its own capture, which must not close the drop-down.</summary>
    private bool _releasingCapture;

    /// <summary>Gets a value indicating whether the combo box holds the mouse capture.</summary>
    internal bool HasCapture => ReferenceEquals(Mouse.Captured, this);

    /// <summary>Registers the mouse capture handlers of every combo box.</summary>
    private static void RegisterCaptureHandlers()
    {
        EventManager.RegisterClassHandler(typeof(ComboBox), Mouse.LostMouseCaptureEvent, new MouseEventHandler(OnLostMouseCapture));
        EventManager.RegisterClassHandler(typeof(ComboBox), Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseButtonDown), true);
    }

    /// <summary>Closes the combo box when the capture moves out of it, and takes the capture back when a part of it gave it up.</summary>
    /// <param name="sender">The combo box.</param>
    /// <param name="e">The capture event.</param>
    private static void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var comboBox = (ComboBox)sender;
        if (comboBox._releasingCapture || ReferenceEquals(Mouse.Captured, comboBox))
        {
            return;
        }

        if (ReferenceEquals(e.OriginalSource, comboBox))
        {
            // The capture is null or not below the combo box: close.
            if (Mouse.Captured is null || !Primitives.MenuBase.IsDescendant(comboBox, Mouse.Captured as DependencyObject))
            {
                comboBox.Close();
            }

            return;
        }

        if (!Primitives.MenuBase.IsDescendant(comboBox, e.OriginalSource as DependencyObject))
        {
            comboBox.Close();
            return;
        }

        // One of the parts gave up the capture, for example a nested drop-down that closed: take it.
        if (comboBox.IsDropDownOpen && Mouse.Captured is null)
        {
            _ = Mouse.Capture(comboBox, CaptureMode.SubTree);
            e.Handled = true;
        }
    }

    /// <summary>Closes the drop-down on a press outside of it: with the capture, all input off the popup has the combo box as its original source.</summary>
    /// <param name="sender">The combo box.</param>
    /// <param name="e">The button event.</param>
    private static void OnMouseButtonDown(object sender, MouseButtonEventArgs e)
    {
        var comboBox = (ComboBox)sender;
        if (comboBox.HasCapture && ReferenceEquals(e.OriginalSource, comboBox))
        {
            comboBox.Close();
        }
    }

    /// <summary>Takes the mouse capture for the sub tree of the combo box when the drop-down opens.</summary>
    private void TakeDropDownCapture() => _ = Mouse.Capture(this, CaptureMode.SubTree);

    /// <summary>Gives the mouse capture up when the drop-down closes.</summary>
    private void ReleaseDropDownCapture()
    {
        if (!HasCapture)
        {
            return;
        }

        _releasingCapture = true;
        try
        {
            _ = Mouse.Capture(null);
        }
        finally
        {
            _releasingCapture = false;
        }
    }

    /// <summary>Closes the drop-down.</summary>
    private void Close() => SetCurrentValue(IsDropDownOpenProperty, false);
}
