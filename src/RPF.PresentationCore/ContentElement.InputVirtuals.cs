// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Provides the overridable input handlers of a content element.</summary>
public partial class ContentElement
{
    /// <summary>Invoked when an unhandled key press reaches this element.</summary>
    /// <param name="e">The key data.</param>
    protected virtual void OnKeyDown(Input.KeyEventArgs e)
    {
    }

    /// <summary>Invoked when an unhandled left mouse button press reaches this element.</summary>
    /// <param name="e">The mouse button data.</param>
    protected virtual void OnMouseLeftButtonDown(Input.MouseButtonEventArgs e)
    {
    }

    /// <summary>Invoked when an unhandled left mouse button release reaches this element.</summary>
    /// <param name="e">The mouse button data.</param>
    protected virtual void OnMouseLeftButtonUp(Input.MouseButtonEventArgs e)
    {
    }
}
