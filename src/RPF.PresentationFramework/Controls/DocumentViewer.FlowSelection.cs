// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <content>Selection, copy and find of the text of a flow document that the viewer shows.</content>
public partial class DocumentViewer
{
    /// <summary>Gets the controller that selects in the pages of a flow document, or null when the viewer shows another kind of document.</summary>
    internal FlowPageSelectionController? FlowSelection => Document is FlowDocument ? field ??= new(this) : null;

    /// <summary>Starts a selection of the text of a flow document with the mouse.</summary>
    /// <param name="e">The mouse event.</param>
    /// <returns>Whether the viewer shows a flow document, so that the fixed selection does not apply.</returns>
    private bool BeginFlowSelection(MouseButtonEventArgs e)
    {
        if (FlowSelection is not { } flow)
        {
            return false;
        }

        _ = Focus();
        _ = Mouse.Captured is not Hyperlink && flow.BeginSelection(e.GetPosition(this), e.ClickCount, (Keyboard.Modifiers & ModifierKeys.Shift) != 0) && CaptureMouse();
        return true;
    }
}
