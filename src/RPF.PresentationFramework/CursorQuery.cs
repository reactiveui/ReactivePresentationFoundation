// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
using System.Windows.Input;

namespace System.Windows;

#nullable disable

/// <summary>Answers the cursor query of framework elements and framework content elements from their Cursor and ForceCursor properties.</summary>
internal static class CursorQuery
{
    /// <summary>Registers the class handler that answers cursor queries for a framework element type.</summary>
    /// <param name="type">The framework element or framework content element type.</param>
    internal static void Register(Type type) =>
        EventManager.RegisterClassHandler(type, Mouse.QueryCursorEvent, new QueryCursorEventHandler(OnQueryCursor), true);

    /// <summary>Shows the cursor again when the cursor properties of the element under the pointer change.</summary>
    /// <param name="d">The element whose property changed.</param>
    /// <param name="e">The change.</param>
    internal static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var mouseOver = d switch
        {
            UIElement element => element.IsMouseOver,
            ContentElement content => content.IsMouseOver,
            _ => false,
        };
        if (!mouseOver)
        {
            return;
        }

        Mouse.UpdateCursor();
    }

    /// <summary>Specifies the cursor of the element when the query is not handled yet or when the element forces its cursor.</summary>
    /// <param name="sender">The element that is queried.</param>
    /// <param name="e">The cursor query.</param>
    private static void OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        var (cursor, force) = sender switch
        {
            FrameworkElement element => (element.Cursor, element.ForceCursor),
            FrameworkContentElement content => (content.Cursor, content.ForceCursor),
            _ => (null, false),
        };
        if (cursor is null || (e.Handled && !force))
        {
            return;
        }

        e.Cursor = cursor;
        e.Handled = true;
    }
}
