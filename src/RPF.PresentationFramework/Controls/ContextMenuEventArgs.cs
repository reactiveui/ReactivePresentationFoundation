// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Describes a context menu request and the cursor position that caused it.</summary>
public sealed class ContextMenuEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ContextMenuEventArgs"/> class.</summary>
    /// <param name="cursorLeft">The cursor horizontal position in root coordinates.</param>
    /// <param name="cursorTop">The cursor vertical position in root coordinates.</param>
    internal ContextMenuEventArgs(double cursorLeft, double cursorTop)
    {
        CursorLeft = cursorLeft;
        CursorTop = cursorTop;
    }

    /// <summary>Gets the cursor horizontal position in root coordinates.</summary>
    public double CursorLeft { get; }

    /// <summary>Gets the cursor vertical position in root coordinates.</summary>
    public double CursorTop { get; }
}
