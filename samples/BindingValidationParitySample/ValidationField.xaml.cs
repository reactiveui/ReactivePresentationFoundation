// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace BindingValidationParitySample;

/// <summary>Composes a labeled editor with WPF validation state and visible feedback.</summary>
public partial class ValidationField : UserControl
{
    /// <summary>The valid-state surface brush.</summary>
    private static readonly SolidColorBrush ValidBackground = new(Color.FromRgb(0xC6, 0xF6, 0xD5));

    /// <summary>The valid-state outline brush.</summary>
    private static readonly SolidColorBrush ValidBorder = new(Color.FromRgb(0x2F, 0x85, 0x5A));

    /// <summary>The invalid-state surface brush.</summary>
    private static readonly SolidColorBrush InvalidBackground = new(Color.FromRgb(0xFE, 0xD7, 0xD7));

    /// <summary>The invalid-state outline brush.</summary>
    private static readonly SolidColorBrush InvalidBorder = new(Color.FromRgb(0xC5, 0x30, 0x30));

    /// <summary>The active binding expression.</summary>
    private BindingExpressionBase? _expression;

    /// <summary>Initializes a new instance of the <see cref="ValidationField"/> class.</summary>
    public ValidationField()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the editor text.</summary>
    public string Text
    {
        get => Editor.Text;
        set => Editor.SetCurrentValue(TextBox.TextProperty, value);
    }

    /// <summary>Gets whether the editor has a validation error.</summary>
    public bool HasError => Validation.GetHasError(Editor);

    /// <summary>Gets the number of errors attached to the editor.</summary>
    public int ErrorCount => Validation.GetErrors(Editor).Count;

    /// <summary>Gets the first validation message.</summary>
    public string ErrorContent => Validation.GetErrors(Editor).Count == 0
        ? string.Empty
        : Validation.GetErrors(Editor)[0].ErrorContent?.ToString() ?? string.Empty;

    /// <summary>Gets one attached error as deterministic display text.</summary>
    /// <param name="index">The error index.</param>
    /// <returns>The error content or an empty string.</returns>
    public string ErrorContentAt(int index) => Validation.GetErrors(Editor)[index].ErrorContent?.ToString() ?? string.Empty;

    /// <summary>Configures the composed field and attaches its binding.</summary>
    /// <param name="label">The field label.</param>
    /// <param name="description">The validation behavior description.</param>
    /// <param name="binding">The native WPF-compatible binding.</param>
    public void Configure(string label, string description, Binding binding)
    {
        FieldLabel.Text = label;
        FieldDescription.Text = description;
        _expression = Editor.SetBinding(TextBox.TextProperty, binding);
        RefreshFeedback();
    }

    /// <summary>Explicitly transfers the current editor value to its source.</summary>
    public void UpdateSource() => _expression?.UpdateSource();

    /// <summary>Refreshes the editor from its source.</summary>
    public void UpdateTarget() => _expression?.UpdateTarget();

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        Validation.AddErrorHandler(this, OnValidationError);
    }

    /// <summary>Updates visible feedback after a bubbling Validation.Error notification.</summary>
    /// <param name="sender">The composed field.</param>
    /// <param name="args">The validation change.</param>
    private void OnValidationError(object? sender, ValidationErrorEventArgs args) => RefreshFeedback();

    /// <summary>Projects attached validation state into durable cross-platform visuals.</summary>
    private void RefreshFeedback()
    {
        if (!HasError)
        {
            StateBadge.Text = "VALID";
            StateBadge.Foreground = ValidBorder;
            StateSurface.Background = ValidBackground;
            StateSurface.BorderBrush = ValidBorder;
            ErrorMessage.Text = string.Empty;
            return;
        }

        StateBadge.Text = "INVALID";
        StateBadge.Foreground = InvalidBorder;
        StateSurface.Background = InvalidBackground;
        StateSurface.BorderBrush = InvalidBorder;
        ErrorMessage.Text = ErrorContent;
    }
}
