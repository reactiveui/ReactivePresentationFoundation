// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Drop-down lifecycle hooks and selection-box state of <see cref="ComboBox"/>.</summary>
public partial class ComboBox
{
    /// <summary>Identifies the property that preserves a user-entered prefix during text search.</summary>
    public static readonly DependencyProperty ShouldPreserveUserEnteredPrefixProperty = DependencyProperty.Register(
        nameof(ShouldPreserveUserEnteredPrefix),
        typeof(bool),
        typeof(ComboBox),
        new FrameworkPropertyMetadata(false));

    /// <summary>Gets or sets whether text search keeps the prefix typed by the user.</summary>
    public bool ShouldPreserveUserEnteredPrefix
    {
        get => (bool)GetValue(ShouldPreserveUserEnteredPrefixProperty);
        set => SetValue(ShouldPreserveUserEnteredPrefixProperty, value);
    }

    /// <summary>Gets whether the selection box is drawn highlighted.</summary>
    protected internal bool IsSelectionBoxHighlighted => IsKeyboardFocusWithin && !IsDropDownOpen;

    /// <summary>Raises the <see cref="DropDownOpened"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDropDownOpened(EventArgs e) => DropDownOpened?.Invoke(this, e);

    /// <summary>Raises the <see cref="DropDownClosed"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDropDownClosed(EventArgs e) => DropDownClosed?.Invoke(this, e);
}
