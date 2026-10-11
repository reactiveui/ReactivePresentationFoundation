// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorMouse.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows;

/// <summary>Shows the text insertion cursor over the text of text controls.</summary>
internal static class TextCursorQuery
{
    /// <summary>Registers the class handler that answers cursor queries for a text control type.</summary>
    /// <param name="type">The text control type.</param>
    internal static void Register(Type type) =>
        EventManager.RegisterClassHandler(type, Mouse.QueryCursorEvent, new QueryCursorEventHandler(OnQueryCursor));

    /// <summary>Specifies the text insertion cursor unless the pointer is over the chrome of the control, such as a scroll bar.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The cursor query.</param>
    private static void OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        for (var visual = e.OriginalSource as DependencyObject; visual is not null && !ReferenceEquals(visual, sender); visual = VisualTreeHelper.GetParent(visual))
        {
            if (visual is ScrollBar)
            {
                return;
            }
        }

        e.Cursor = Cursors.IBeam;
        e.Handled = true;
    }
}
