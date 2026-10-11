// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Represents one selectable item inside a list view.</summary>
public class ListViewItem : ListBoxItem
{
    /// <summary>Sets the default style key of this container.</summary>
    /// <param name="key">The style key supplied by the view.</param>
    internal void SetDefaultStyleKey(object key) => DefaultStyleKey = key;

    /// <summary>Clears the default style key of this container.</summary>
    internal void ClearDefaultStyleKey() => ClearValue(DefaultStyleKeyProperty);
}
