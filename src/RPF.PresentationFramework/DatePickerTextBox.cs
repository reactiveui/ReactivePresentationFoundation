// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/DatePickerTextBox.cs.
using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>Edits the date text shown by a date picker, and shows a watermark while it is empty.</summary>
[TemplatePart(Name = ElementContentName, Type = typeof(ContentControl))]
public sealed class DatePickerTextBox : TextBox
{
    /// <summary>Identifies the internal watermark content without adding public API.</summary>
    internal static readonly DependencyProperty WatermarkProperty = DependencyProperty.Register(
        nameof(Watermark),
        typeof(object),
        typeof(DatePickerTextBox),
        new(null, OnWatermarkChanged));

    /// <summary>The name of the part that shows the watermark.</summary>
    private const string ElementContentName = "PART_Watermark";

    /// <summary>The watermark part supplied by the current template.</summary>
    private ContentControl? _watermark;

    /// <summary>Initializes static members of the <see cref="DatePickerTextBox"/> class: the type is the default style key, as in WPF.</summary>
    static DatePickerTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DatePickerTextBox), new FrameworkPropertyMetadata(typeof(DatePickerTextBox)));
        TextProperty.OverrideMetadata(typeof(DatePickerTextBox), new FrameworkPropertyMetadata(OnVisualStatePropertyChanged));
    }

    /// <summary>Initializes a new instance of the <see cref="DatePickerTextBox"/> class.</summary>
    public DatePickerTextBox()
    {
        SetCurrentValue(WatermarkProperty, "<Enter text here>");
        Loaded += OnLoaded;
        IsEnabledChanged += OnDatePickerTextBoxIsEnabledChanged;
    }

    /// <summary>Gets or sets the internal placeholder content.</summary>
    internal object? Watermark { get => GetValue(WatermarkProperty); set => SetValue(WatermarkProperty, value); }

    /// <summary>Connects the watermark part of the template to the watermark.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _watermark = GetTemplateChild(ElementContentName) as ContentControl;

        // The watermark is no public property, because its implementation may change when a watermark text box is added; the binding is made in code.
        // It names the dependency property rather than a CLR property name, which a Native AOT executable could not look up.
        _ = _watermark?.SetBinding(ContentControl.ContentProperty, new Binding { Path = new(WatermarkProperty), Source = this });
        RestrictWatermark();
    }

    /// <summary>Moves the text box to the watermarked or the unwatermarked state, as <c>DatePickerTextBox.ChangeVisualState</c> of WPF does.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal override void ChangeVisualState(bool useTransitions)
    {
        base.ChangeVisualState(useTransitions);
        if (Watermark is not null && string.IsNullOrEmpty(Text))
        {
            VisualStates.GoToState(this, useTransitions, VisualStates.StateWatermarked, VisualStates.StateUnwatermarked);
        }
        else
        {
            _ = VisualStateManager.GoToState(this, VisualStates.StateUnwatermarked, useTransitions);
        }
    }

    /// <summary>Selects the text when the box gets the focus.</summary>
    /// <param name="e">The routed event data.</param>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (!IsEnabled || string.IsNullOrEmpty(Text))
        {
            return;
        }

        Select(0, Text.Length);
    }

    /// <summary>Updates the visual state and keeps a watermark control out of the focus and the hit testing.</summary>
    /// <param name="owner">The date editor.</param>
    /// <param name="e">The watermark change.</param>
    private static void OnWatermarkChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
    {
        var editor = (DatePickerTextBox)owner;
        editor.RestrictWatermark();
        editor.UpdateVisualState();
    }

    /// <summary>Applies the template again once the box is loaded, so that the watermark part exists.</summary>
    /// <param name="sender">The date editor.</param>
    /// <param name="e">The load event.</param>
    private void OnLoaded(object sender, RoutedEventArgs e) => _ = ApplyTemplate();

    /// <summary>Makes the box read only while it is disabled, as WPF does.</summary>
    /// <param name="sender">The date editor.</param>
    /// <param name="e">The change of <see cref="UIElement.IsEnabled"/>.</param>
    private void OnDatePickerTextBoxIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e) => SetCurrentValue(IsReadOnlyProperty, !(bool)e.NewValue!);

    /// <summary>Keeps a watermark that is a control out of the tab order and out of the hit testing.</summary>
    private void RestrictWatermark()
    {
        if (_watermark is null || Watermark is not Control watermark)
        {
            return;
        }

        watermark.IsTabStop = false;
        watermark.IsHitTestVisible = false;
    }
}
