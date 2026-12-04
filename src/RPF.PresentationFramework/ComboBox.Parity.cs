// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ComboBox.cs.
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

    /// <summary>Identifies the read-only IsSelectionBoxHighlighted property. It is private in WPF; the theme assemblies of RPF read it as an internal member.</summary>
    internal static readonly DependencyProperty IsSelectionBoxHighlightedProperty;

    /// <summary>Authorizes changes to the highlight of the selection box.</summary>
    private static readonly DependencyPropertyKey IsSelectionBoxHighlightedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsSelectionBoxHighlighted),
        typeof(bool),
        typeof(ComboBox),
        new FrameworkPropertyMetadata(false, null, static (o, _) => ((ComboBox)o).ShouldHighlightSelectionBox()));

    /// <summary>Gets or sets whether text search keeps the prefix typed by the user.</summary>
    public bool ShouldPreserveUserEnteredPrefix
    {
        get => (bool)GetValue(ShouldPreserveUserEnteredPrefixProperty);
        set => SetValue(ShouldPreserveUserEnteredPrefixProperty, value);
    }

    /// <summary>Gets whether the selection box is drawn highlighted.</summary>
    public bool IsSelectionBoxHighlighted => (bool)GetValue(IsSelectionBoxHighlightedProperty);

    /// <summary>Updates the highlight of the selection box when the keyboard focus enters or leaves the combo box.</summary>
    /// <param name="e">The change of the property.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        CoerceValue(IsSelectionBoxHighlightedProperty);
    }

    /// <summary>Raises the <see cref="DropDownOpened"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDropDownOpened(EventArgs e) => DropDownOpened?.Invoke(this, e);

    /// <summary>Raises the <see cref="DropDownClosed"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDropDownClosed(EventArgs e) => DropDownClosed?.Invoke(this, e);

    /// <summary>Decides whether the selection box is highlighted, which it is while the focus is within a closed combo box.</summary>
    /// <returns>Whether the selection box is highlighted.</returns>
    private bool ShouldHighlightSelectionBox()
    {
        if (!IsDropDownOpen && IsKeyboardFocusWithin)
        {
            return true;
        }

        return SelectedItem is ComboBoxItem { IsHighlighted: true } highlighted
            && _selectionVisual is { } visual
            && ReferenceEquals(highlighted.Content, visual.Source);
    }

    /// <summary>Tells the automation peer of the combo box about a change of the expanded state or of the text.</summary>
    /// <param name="e">The change of the property.</param>
    private void RaiseAutomationPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property != IsDropDownOpenProperty && e.Property != TextProperty)
        {
            return;
        }

        if (Automation.Peers.UIElementAutomationPeer.FromElement(this) is not Automation.Peers.ComboBoxAutomationPeer peer)
        {
            return;
        }

        if (e.Property == IsDropDownOpenProperty)
        {
            peer.RaiseExpandCollapseAutomationEvent((bool)e.OldValue!, (bool)e.NewValue!);
            return;
        }

        peer.RaiseValuePropertyChangedEvent((string)e.OldValue ?? string.Empty, (string)e.NewValue ?? string.Empty);
    }
}
