// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the control that shows a key tip, and its default style.</summary>
[NotInParallel]
public sealed class KeyTipControlTests
{
    /// <summary>The text of the key tip.</summary>
    private const string Text = "FN";

    /// <summary>The name of the border around the key tip.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border with the highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The smallest width of a key tip.</summary>
    private const double SmallestWidth = 20;

    /// <summary>The space left and right of the text.</summary>
    private const double HorizontalPadding = 3;

    /// <summary>The space a test sets around the text.</summary>
    private const double ChangedPadding = 7;

    /// <summary>The number of stops of the highlight.</summary>
    private const int HighlightStops = 2;

    /// <summary>Verifies the text property is registered as in WPF and the control takes no input.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheControlHasATextAndTakesNoInput()
    {
        var control = new KeyTipControl();
        var defaults = (control.Text, control.Focusable, control.IsHitTestVisible);

        control.Text = Text;

        await Assert.That(defaults).IsEqualTo((string.Empty, false, false));
        await Assert.That(control.GetValue(KeyTipControl.TextProperty)).IsEqualTo(Text);
        await Assert.That(KeyTipControl.TextProperty.Name).IsEqualTo(nameof(Text));
        await Assert.That(KeyTipControl.TextProperty.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(KeyTipControl.TextProperty.OwnerType).IsEqualTo(typeof(KeyTipControl));
        await Assert.That(KeyTipControl.TextProperty.GetMetadata(typeof(KeyTipControl))).IsTypeOf<FrameworkPropertyMetadata>();
    }

    /// <summary>Verifies the default style sets the colors, the border, the padding, the smallest width and the status font of the system.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheDefaultStyleSetsTheLookOfWpf()
    {
        var control = Prepare(new());

        await Assert.That((control.Background as SolidColorBrush)?.Color).IsEqualTo(Color.FromRgb(0xDF, 0xE9, 0xF5));
        await Assert.That((control.BorderBrush as SolidColorBrush)?.Color).IsEqualTo(Color.FromRgb(0xB9, 0xC9, 0xDA));
        await Assert.That(control.BorderThickness).IsEqualTo(new(1));
        await Assert.That(control.Padding).IsEqualTo(new(HorizontalPadding, 0, HorizontalPadding, 0));
        await Assert.That(control.MinWidth).IsEqualTo(SmallestWidth);
        await Assert.That(control.FontSize).IsEqualTo(SystemFonts.CaptionFontSize);
        await Assert.That(control.FontStyle).IsEqualTo(SystemFonts.StatusFontStyle);
        await Assert.That(control.FontWeight).IsEqualTo(SystemFonts.StatusFontWeight);
        await Assert.That(control.FontFamily).IsEqualTo(SystemFonts.StatusFontFamily);
        await Assert.That(control.Foreground).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
    }

    /// <summary>
    /// Verifies the default template is a border with rounded corners around a highlight around the text, and that its parts follow
    /// the background, the border, the padding and the text of the control.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheDefaultTemplateFollowsTheControl()
    {
        var control = Prepare(new KeyTipControl { Text = Text });
        var outer = Find(control, OuterBorderName);
        var inner = Find(control, InnerBorderName);
        var text = (TextBlock)inner.Child!;
        var highlight = (LinearGradientBrush)inner.Background!;

        control.Background = Brushes.Red;
        control.BorderBrush = Brushes.Blue;
        control.BorderThickness = new(HighlightStops);
        control.Padding = new(ChangedPadding);
        control.Text = InnerBorderName;

        await Assert.That(VisualTreeHelper.GetChild(control, 0)).IsSameReferenceAs(outer);
        await Assert.That(outer.Child).IsSameReferenceAs(inner);
        await Assert.That(outer.CornerRadius).IsEqualTo(new(1));
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(outer.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(outer.BorderThickness).IsEqualTo(new(HighlightStops));
        await Assert.That(inner.Padding).IsEqualTo(new(ChangedPadding));
        await Assert.That(text.Text).IsEqualTo(InnerBorderName);
        await Assert.That(text.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(highlight.GradientStops.Count).IsEqualTo(HighlightStops);
        await Assert.That(highlight.GradientStops[0].Color).IsEqualTo(Color.FromArgb(0xCA, 0xFF, 0xFF, 0xFF));
        await Assert.That(highlight.GradientStops[1].Color).IsEqualTo(Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF));
        await Assert.That(highlight.EndPoint).IsEqualTo(new(0, 1));
    }

    /// <summary>Verifies the text of the key tip of a disabled element is gray, and takes the color of the control again when enabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ADisabledKeyTipIsGray()
    {
        var control = Prepare(new KeyTipControl { Text = Text });
        var outer = Find(control, OuterBorderName);
        var enabled = TextElement.GetForeground(outer);

        control.IsEnabled = false;
        var disabled = (TextElement.GetForeground(outer) as SolidColorBrush)?.Color;
        control.IsEnabled = true;

        await Assert.That(enabled).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(disabled).IsEqualTo(Color.FromRgb(0x9E, 0x9E, 0x9E));
        await Assert.That(TextElement.GetForeground(outer)).IsSameReferenceAs(enabled);
    }

    /// <summary>
    /// Verifies the key tip takes the tooltip colors of the system under high contrast, without its highlight, shows the key tip of a
    /// disabled element in the gray text color, and returns to its own colors afterwards.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheKeyTipUsesTheSystemColorsUnderHighContrast()
    {
        var control = Prepare(new KeyTipControl { Text = Text, Background = Brushes.Red });
        var outer = Find(control, OuterBorderName);
        var inner = Find(control, InnerBorderName);
        var highlight = inner.Background;

        var contrasted = InHighContrast(() => (Fill: outer.Background, Edge: outer.BorderBrush, Text: TextElement.GetForeground(outer), Inner: inner.Background));
        control.IsEnabled = false;
        var disabled = InHighContrast(() => TextElement.GetForeground(outer));
        control.IsEnabled = true;

        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.InfoBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.InfoTextBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.InfoTextBrush);
        await Assert.That(contrasted.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(inner.Background).IsSameReferenceAs(highlight);
        await Assert.That(TextElement.GetForeground(outer)).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
    }

    /// <summary>Reads values while a source reports high contrast, and returns to the setting of the desktop afterwards.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="read">Reads the values.</param>
    /// <returns>The values read under high contrast.</returns>
    private static T InHighContrast<T>(Func<T> read)
    {
        try
        {
            PresentationRuntime.HighContrastSource = new HighContrastOn();
            return read();
        }
        finally
        {
            PresentationRuntime.HighContrastSource = null;
        }
    }

    /// <summary>Activates the default style of a key tip control and applies its template.</summary>
    /// <param name="control">The control to prepare.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static KeyTipControl Prepare(KeyTipControl control)
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }

    /// <summary>Finds a named border of the template of a key tip control.</summary>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the border.</param>
    /// <returns>The border.</returns>
    private static Border Find(KeyTipControl control, string name) => (Border)control.Template!.FindName(name, control)!;

    /// <summary>A source that reports high contrast.</summary>
    private sealed class HighContrastOn : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast => true;
    }
}
