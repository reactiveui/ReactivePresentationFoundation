// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a binding as the value of a style setter is evaluated for each element the style applies to, as in WPF.</summary>
public sealed class StyleSetterBindingTests
{
    /// <summary>A width a binding supplies.</summary>
    private const double BoundWidth = 50;

    /// <summary>Verifies elements that share a style each get the value the binding has for them, and follow their own source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachElementEvaluatesTheBindingForItself()
    {
        var style = CreateStyle(Border.BackgroundProperty, Border.BorderBrushProperty);
        var first = new Border { BorderBrush = Brushes.Red, Style = style };
        var second = new Border { BorderBrush = Brushes.Blue, Style = style };
        var initial = first.Background;

        first.BorderBrush = Brushes.Green;

        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(initial).IsSameReferenceAs(Brushes.Red);
        await Assert.That(first.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(second.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Verifies a local value takes precedence over the bound setter and gives way to it again when it is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalValueTakesPrecedence()
    {
        var border = new Border { BorderBrush = Brushes.Red, Style = CreateStyle(Border.BackgroundProperty, Border.BorderBrushProperty) };

        border.Background = Brushes.Yellow;
        var local = border.Background;
        border.BorderBrush = Brushes.Blue;
        var stillLocal = border.Background;
        border.ClearValue(Border.BackgroundProperty);

        await Assert.That(local).IsSameReferenceAs(Brushes.Yellow);
        await Assert.That(stillLocal).IsSameReferenceAs(Brushes.Yellow);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Verifies a binding that has no value the property accepts leaves the property at its default until it has one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingWithoutAValueGivesTheDefault()
    {
        var border = new Border { Style = CreateStyle(FrameworkElement.WidthProperty, FrameworkElement.TagProperty) };
        var withoutValue = border.Width;

        border.Tag = BoundWidth;
        var bound = border.Width;
        border.Tag = nameof(BoundWidth);

        await Assert.That(double.IsNaN(withoutValue)).IsTrue();
        await Assert.That(bound).IsEqualTo(BoundWidth);
        await Assert.That(double.IsNaN(border.Width)).IsTrue();
    }

    /// <summary>Verifies a binding without a source reads the data context of the element, and follows it when it is replaced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingReadsTheDataContext()
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, new Binding { Path = new(Border.BorderBrushProperty) }));
        var border = new Border { DataContext = new Border { BorderBrush = Brushes.Red }, Style = style };
        var initial = border.Background;

        border.DataContext = new Border { BorderBrush = Brushes.Blue };

        await Assert.That(initial).IsSameReferenceAs(Brushes.Red);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Verifies the setter of a style trigger can be bound: its value applies while the trigger is active and follows its source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerSetterCanBeBound()
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Red));
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(Border.BackgroundProperty, CreateBinding(Border.BorderBrushProperty)));
        style.Triggers.Add(disabled);
        var border = new Border { BorderBrush = Brushes.Blue, Style = style };
        var enabled = border.Background;

        border.IsEnabled = false;
        var triggered = border.Background;
        border.BorderBrush = Brushes.Green;
        var followed = border.Background;
        border.IsEnabled = true;

        await Assert.That(enabled).IsSameReferenceAs(Brushes.Red);
        await Assert.That(triggered).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(followed).IsSameReferenceAs(Brushes.Green);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>
    /// Verifies the setter of a trigger of a control template can be bound: the element it targets evaluates the binding for itself,
    /// here to a property of its templated parent, follows the source, and returns to its template value when the trigger ends.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateTriggerSetterCanBeBound()
    {
        const string PartName = "part";
        var template = new ControlTemplate(typeof(Control))
        {
            Factory = static _ =>
            {
                var part = new Border { Name = PartName };
                part.SetTemplateValue(Border.BackgroundProperty, Brushes.Red);
                return part;
            },
        };
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        var parentBorderBrush = new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(Control.BorderBrushProperty) };
        disabled.Setters.Add(new Setter(Border.BackgroundProperty, parentBorderBrush, PartName));
        template.Triggers.Add(disabled);
        var first = new Control { Template = template, BorderBrush = Brushes.Blue };
        var second = new Control { Template = template, BorderBrush = Brushes.Green, IsEnabled = false };
        _ = first.ApplyTemplate();
        _ = second.ApplyTemplate();
        var firstPart = (Border)template.FindName(PartName, first)!;
        var secondPart = (Border)template.FindName(PartName, second)!;
        var enabled = firstPart.Background;

        first.IsEnabled = false;
        var triggered = firstPart.Background;
        first.BorderBrush = Brushes.Yellow;
        var followed = firstPart.Background;
        first.IsEnabled = true;

        await Assert.That(enabled).IsSameReferenceAs(Brushes.Red);
        await Assert.That(triggered).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(followed).IsSameReferenceAs(Brushes.Yellow);
        await Assert.That(firstPart.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(secondPart.Background).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies an element that loses the style loses the bound value and stops following the source of the binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedStyleStopsFollowingTheSource()
    {
        var border = new Border { BorderBrush = Brushes.Red, Style = CreateStyle(Border.BackgroundProperty, Border.BorderBrushProperty) };

        border.Style = null;
        var withoutStyle = border.Background;
        border.BorderBrush = Brushes.Blue;

        await Assert.That(withoutStyle).IsNull();
        await Assert.That(border.Background).IsNull();
    }

    /// <summary>Verifies a property of type object gets the value of the binding, never the binding itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectPropertyGetsTheValueOfTheBinding()
    {
        var border = new Border { BorderBrush = Brushes.Red, Style = CreateStyle(FrameworkElement.TagProperty, Border.BorderBrushProperty) };

        await Assert.That(border.Tag).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies a content element, which cannot evaluate a binding of a setter yet, rejects the style instead of using the binding as a value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementRejectsABoundSetter()
    {
        var style = new Style(typeof(Paragraph));
        style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, new Binding { Path = new(FrameworkContentElement.NameProperty) }));
        var paragraph = new Paragraph();

        await Assert.That(() => paragraph.Style = style).Throws<NotSupportedException>();
        await Assert.That(paragraph.Style).IsNull();
        await Assert.That(paragraph.Tag).IsNull();
    }

    /// <summary>Creates a style for borders with one setter that takes its value from another property of the styled border.</summary>
    /// <param name="target">The property the setter sets.</param>
    /// <param name="source">The property of the border the value comes from.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(DependencyProperty target, DependencyProperty source)
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(target, CreateBinding(source)));
        return style;
    }

    /// <summary>Creates a binding to a property of the element it is evaluated for.</summary>
    /// <param name="source">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateBinding(DependencyProperty source) => new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(source) };
}
