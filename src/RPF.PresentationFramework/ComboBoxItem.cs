// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays selectable content in a <see cref="ComboBox"/> dropdown.</summary>
public class ComboBoxItem : ListBoxItem
{
    /// <summary>Identifies whether the dropdown item is highlighted.</summary>
    public static readonly DependencyProperty IsHighlightedProperty;

    /// <summary>Authorizes changes to the highlighted state.</summary>
    private static readonly DependencyPropertyKey IsHighlightedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsHighlighted),
        typeof(bool),
        typeof(ComboBoxItem),
        new(false));

    /// <summary>Initializes the highlighted dependency property.</summary>
    static ComboBoxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ComboBoxItem), new FrameworkPropertyMetadata(typeof(ComboBoxItem)));
        IsHighlightedProperty = IsHighlightedPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets whether this item is highlighted in the dropdown.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1624",
        Justification = "The canonical WPF contract requires IsHighlighted to expose a public getter and protected setter.")]
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty)!;
        protected set => SetValue(IsHighlightedPropertyKey, value);
    }

    /// <summary>Updates highlighting during an owning selection transaction.</summary>
    /// <param name="highlighted">Whether this item is highlighted.</param>
    internal void SetHighlighted(bool highlighted)
    {
        IsHighlighted = highlighted;
        ComboBoxOwner?.CoerceValue(ComboBox.IsSelectionBoxHighlightedProperty);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != ContentProperty && e.Property != ContentTemplateProperty && e.Property != ContentTemplateSelectorProperty)
        {
            return;
        }

        ComboBoxOwner?.RefreshSelectedItem();
    }
}
