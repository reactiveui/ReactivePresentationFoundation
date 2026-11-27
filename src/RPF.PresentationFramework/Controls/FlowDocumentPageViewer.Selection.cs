// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <content>Selects text of the displayed flow document with the mouse and the keyboard, and copies it.</content>
public partial class FlowDocumentPageViewer
{
    /// <summary>Gets the selection over the displayed flow document, or null when no flow document is displayed.</summary>
    /// <remarks>
    /// The selection is the one of the document, which every page view of the document shows. The mouse, the keyboard, the Find command, annotations and
    /// automation select through it.
    /// </remarks>
#nullable disable annotations
    public TextSelection Selection => SelectionController.Selection;
#nullable restore annotations

    /// <summary>Gets the controller that selects in the pages of the viewer.</summary>
    internal FlowPageSelectionController SelectionController => field ??= CreateSelectionController();

    /// <inheritdoc/>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        SetValue(IsSelectionActiveProperty, IsKeyboardFocusWithin);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonDown(e);
        if (e.Handled || Mouse.Captured is Hyperlink)
        {
            return;
        }

        _ = Focus();
        _ = SelectionController.BeginSelection(e.GetPosition(this), e.ClickCount, (Keyboard.Modifiers & ModifierKeys.Shift) != 0) && CaptureMouse();
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseMove(e);
        SelectionController.ExtendSelection(e.GetPosition(this));
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonUp(e);
        SelectionController.EndSelection();
        if (!IsMouseCaptured)
        {
            return;
        }

        ReleaseMouseCapture();
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnLostMouseCapture(e);
        SelectionController.EndSelection();
    }

    /// <summary>Registers the commands that select and copy text.</summary>
    private static void RegisterSelectionCommands()
    {
        TextEditorCommands.RegisterSelectionCommands(typeof(FlowDocumentPageViewer));
        Bind(ApplicationCommands.Copy, static v => v.SelectionController.Copy(), static v => v.SelectionController.HasSelection);
    }

    /// <summary>Creates the controller, with the appearance that the properties of the viewer set.</summary>
    /// <returns>The controller.</returns>
    private FlowPageSelectionController CreateSelectionController()
    {
        FlowPageSelectionController controller = new(this);
        controller.SetAppearance(SelectionBrush, SelectionOpacity, IsInactiveSelectionHighlightEnabled);
        return controller;
    }

    /// <summary>Draws the selection with the brush and the opacity of the viewer.</summary>
    private void OnSelectionAppearanceChanged() => SelectionController.SetAppearance(SelectionBrush, SelectionOpacity, IsInactiveSelectionHighlightEnabled);
}
