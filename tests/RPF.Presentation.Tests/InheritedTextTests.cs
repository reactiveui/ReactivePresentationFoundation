// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies text inheritance, value precedence, and reactive notifications.</summary>
[NotInParallel]
public sealed class InheritedTextTests
{
    /// <summary>Passes ancestor brushes through panels and publishes subsequent changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForegroundFlowsThroughPanelsReactively()
    {
        var first = Brushes.Red;
        var second = Brushes.White;
        var root = new UserControl { Foreground = first };
        var panel = new StackPanel();
        var text = new TextBlock();
        _ = panel.Children.Add(text);
        root.Content = panel;
        var initial = text.Foreground;
        var observed = new List<object?>();
        using var subscription = text.ObserveValue(TextBlock.ForegroundProperty).Subscribe(new Observer<object?>(observed.Add));
        root.Foreground = second;
        var changed = text.Foreground;
        text.Foreground = first;
        root.Foreground = Brushes.Black;
        var local = text.Foreground;
        text.ClearValue(TextBlock.ForegroundProperty);
        var restored = text.Foreground;
        await Assert.That(initial).IsSameReferenceAs(first);
        await Assert.That(changed).IsSameReferenceAs(second);
        await Assert.That(observed).Contains(second);
        await Assert.That(local).IsSameReferenceAs(first);
        await Assert.That(((SolidColorBrush)restored).Color).IsEqualTo(Colors.Black);
    }

    /// <summary>Restores inherited font size after removing a style and after reparenting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleAndReparentingPreserveFontPrecedence()
    {
        const double FirstSize = 18;
        const double SecondSize = 24;
        const double StyledSize = 30;
        var first = new UserControl { FontSize = FirstSize };
        var second = new UserControl { FontSize = SecondSize };
        var text = new TextBlock();
        first.Content = text;
        var initial = text.FontSize;
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.FontSizeProperty, StyledSize));
        text.Style = style;
        var styled = text.FontSize;
        first.Content = null;
        second.Content = text;
        var retained = text.FontSize;
        text.Style = null;
        var inherited = text.FontSize;
        await Assert.That(initial).IsEqualTo(FirstSize);
        await Assert.That(styled).IsEqualTo(StyledSize);
        await Assert.That(retained).IsEqualTo(StyledSize);
        await Assert.That(inherited).IsEqualTo(SecondSize);
    }

    /// <summary>Updates generated content text when its ancestor palette changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedContentTextRetainsInheritance()
    {
        const double FontSize = 24;
        var label = new ContentControl { Content = "Inherited content" };
        var root = new UserControl { Content = label, Foreground = Brushes.Red, FontSize = FontSize };
        var previous = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
        try
        {
            root.Measure(new(FontSize, FontSize));
        }
        finally
        {
            LayoutTestServices.RestoreMeasurer(previous);
        }

        // As in WPF, the content presenter of the theme template of the content control generates the text.
        var text = ThemeTemplateTree.FindDescendant<TextBlock>(label) ?? throw new InvalidOperationException("The label did not create text content.");

        var initial = text.Foreground;
        root.Foreground = Brushes.White;
        var changed = text.Foreground;
        var size = text.FontSize;
        await Assert.That(((SolidColorBrush)initial).Color).IsEqualTo(Colors.Red);
        await Assert.That(((SolidColorBrush)changed).Color).IsEqualTo(Colors.White);
        await Assert.That(size).IsEqualTo(FontSize);
    }

    /// <summary>Matches observed native theme text defaults while inheriting font size.</summary>
    /// <param name="controlName">The themed control.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(TextBox))]
    [Arguments(nameof(Button))]
    [Arguments(nameof(Label))]
    [Arguments(nameof(CheckBox))]
    [Arguments(nameof(RadioButton))]
    [Arguments(nameof(Expander))]
    public async Task ThemeTextDefaultsRemainReadable(string controlName)
    {
        const double FontSize = 24;
        Control control = controlName switch
        {
            nameof(TextBox) => new TextBox(),
            nameof(Button) => new Button(),
            nameof(Label) => new Label(),
            nameof(CheckBox) => new CheckBox(),
            nameof(RadioButton) => new RadioButton(),
            nameof(Expander) => new Expander(),
            _ => throw new ArgumentException("Unknown themed control.", nameof(controlName)),
        };
        var root = new UserControl { Foreground = Brushes.Red, FontSize = FontSize, Content = control };
        var color = ((SolidColorBrush)control.Foreground).Color;
        var size = control.FontSize;
        control.Foreground = Brushes.White;
        var explicitColor = ((SolidColorBrush)control.Foreground).Color;
        var attached = ReferenceEquals(root.Content, control);
        var inherits = Control.ForegroundProperty.GetMetadata(control.GetType()) is FrameworkPropertyMetadata { Inherits: true };
        await Assert.That(color).IsEqualTo(Colors.Black);
        await Assert.That(size).IsEqualTo(FontSize);
        await Assert.That(explicitColor).IsEqualTo(Colors.White);
        await Assert.That(attached).IsTrue();
        await Assert.That(inherits).IsTrue();
    }

    /// <summary>Restores theme defaults after removing an application style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationStyleOverridesThemeBeforeLocalValues()
    {
        var button = new Button();
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.Red));
        button.Style = style;
        var styled = ((SolidColorBrush)button.Foreground).Color;
        button.Foreground = Brushes.White;
        var local = ((SolidColorBrush)button.Foreground).Color;
        button.ClearValue(Control.ForegroundProperty);
        var restoredStyle = ((SolidColorBrush)button.Foreground).Color;
        button.Style = null;
        var restoredTheme = ((SolidColorBrush)button.Foreground).Color;
        await Assert.That(styled).IsEqualTo(Colors.Red);
        await Assert.That(local).IsEqualTo(Colors.White);
        await Assert.That(restoredStyle).IsEqualTo(Colors.Red);
        await Assert.That(restoredTheme).IsEqualTo(Colors.Black);
    }

    /// <summary>Provides deterministic dimensions for the content inheritance scenario.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <summary>Measures a string without native font services.</summary>
        /// <param name="text">The content.</param>
        /// <param name="fontSize">The requested font size.</param>
        /// <returns>The bounded test dimensions.</returns>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
