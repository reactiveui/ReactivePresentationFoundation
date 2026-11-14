// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>Edits the date text shown by a date picker.</summary>
public sealed class DatePickerTextBox : TextBox
{
    /// <summary>Identifies the internal watermark content without adding public API.</summary>
    internal static readonly DependencyProperty WatermarkProperty = DependencyProperty.Register(
        nameof(Watermark),
        typeof(object),
        typeof(DatePickerTextBox),
        new("<Enter text here>", OnWatermarkChanged));

    /// <summary>The portable default definition used only when no application template takes precedence.</summary>
    private static readonly ControlTemplate DefaultTemplate;

    /// <summary>The watermark part supplied by the current template.</summary>
    private ContentControl? _watermark;

    /// <summary>Registers the editor's deferred watermark presentation.</summary>
    static DatePickerTextBox()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ContentControl));
        DefaultTemplate = CreateDefaultTemplate();
        DefaultControlStyle.Register(typeof(DatePickerTextBox), Brushes.Black, Brushes.White, template: DefaultTemplate);
    }

    /// <summary>Initializes a new instance of the <see cref="DatePickerTextBox"/> class.</summary>
    public DatePickerTextBox() => TextChanged += OnEditorTextChanged;

    /// <summary>Gets or sets the internal placeholder content.</summary>
    internal object? Watermark { get => GetValue(WatermarkProperty); set => SetCurrentValue(WatermarkProperty, value); }

    /// <summary>Connects the canonical watermark part while retaining the normal text editor.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _watermark = GetTemplateChild("PART_Watermark") as ContentControl;
        if (_watermark is not null)
        {
            _ = BindingOperations.SetBinding(_watermark, ContentControl.ContentProperty, new Binding { Source = this, Path = new(WatermarkProperty) });
        }

        UpdateDefaultWatermarkVisibility();
    }

    /// <summary>Measures editor content together with its template, retaining watermark width while text is present.</summary>
    /// <param name="availableSize">The available editor size.</param>
    /// <returns>The combined editor and template content size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        var text = base.MeasureCore(availableSize);
        var horizontal = Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right;
        var vertical = Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom;
        var content = MeasureControlContent(new(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical)));
        return new(Math.Max(text.Width, content.Width + horizontal), Math.Max(text.Height, content.Height + vertical));
    }

    /// <summary>Handles focus by using the text box focus behaviour.</summary>
    /// <param name="e">The routed event data.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF DatePickerTextBox protected override.")]
    protected override void OnGotFocus(RoutedEventArgs e) => base.OnGotFocus(e);

    /// <summary>Creates a noninteractive placeholder above the ordinary editor's drawing.</summary>
    /// <returns>The shared deferred template definition.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var watermark = new FrameworkElementFactory(typeof(ContentControl), "PART_Watermark");
        watermark.SetValue(IsHitTestVisibleProperty, false);
        watermark.SetValue(FocusableProperty, false);
        watermark.SetValue(IsTabStopProperty, false);
        watermark.SetValue(ForegroundProperty, Brushes.Gray);
        watermark.SetValue(HorizontalContentAlignmentProperty, HorizontalAlignment.Left);
        watermark.SetValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        return new(typeof(DatePickerTextBox)) { VisualTree = watermark };
    }

    /// <summary>Updates layout when placeholder content changes.</summary>
    /// <param name="owner">The date editor.</param>
    /// <param name="e">The watermark change.</param>
    private static void OnWatermarkChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
    {
        var editor = (DatePickerTextBox)owner;
        editor.InvalidateMeasure();
        editor.UpdateDefaultWatermarkVisibility();
    }

    /// <summary>Updates the portable default state without overriding application template state definitions.</summary>
    /// <param name="sender">The date editor.</param>
    /// <param name="e">The text edit.</param>
    private void OnEditorTextChanged(object sender, TextChangedEventArgs e) => UpdateDefaultWatermarkVisibility();

    /// <summary>Hides the default watermark without collapsing its minimum content width.</summary>
    private void UpdateDefaultWatermarkVisibility()
    {
        if (_watermark is null || !ReferenceEquals(Template, DefaultTemplate))
        {
            return;
        }

        _watermark.Opacity = Watermark is not null && Text.Length == 0 ? 1 : 0;
    }
}
