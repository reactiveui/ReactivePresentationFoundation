// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Provides common editable-text control properties.</summary>
public partial class TextBoxBase : Control
{
    /// <summary>Identifies the read-only state.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(TextBoxBase), new(false));

    /// <summary>Identifies whether tabs are accepted as text.</summary>
    public static readonly DependencyProperty AcceptsTabProperty = DependencyProperty.Register(nameof(AcceptsTab), typeof(bool), typeof(TextBoxBase), new(false));

    /// <summary>Identifies changes to editable text.</summary>
    public static readonly RoutedEvent TextChangedEvent = new(nameof(TextChanged));

    /// <summary>Gets or sets whether user input can change text.</summary>
    public bool IsReadOnly { get => (bool?)GetValue(IsReadOnlyProperty) ?? false; set => SetValue(IsReadOnlyProperty, value); }

    /// <summary>Gets or sets whether the tab key inserts text.</summary>
    public bool AcceptsTab { get => (bool?)GetValue(AcceptsTabProperty) ?? false; set => SetValue(AcceptsTabProperty, value); }

    /// <summary>Publishes changes to the editable text.</summary>
    /// <param name="e">The text change.</param>
    protected virtual void OnTextChanged(TextChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        e.RoutedEvent = TextChangedEvent;
        e.Source = this;
        RaiseEvent(e);
    }
}
