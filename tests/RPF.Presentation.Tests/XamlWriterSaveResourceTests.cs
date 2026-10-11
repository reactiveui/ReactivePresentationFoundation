// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Tests keyed resources, styles, triggers, templates and expressions written by XamlWriter.Save.</summary>
[NotInParallel]
public sealed class XamlWriterSaveResourceTests
{
    /// <summary>The width a style setter assigns.</summary>
    private const double SetterWidth = 50;

    /// <summary>The key of the width resource.</summary>
    private const string WidthKey = "width";

    /// <summary>The width resource.</summary>
    private const double ResourceWidth = 42;

    /// <summary>The key of the brush resource.</summary>
    private const string BrushKey = "brush";

    /// <summary>Verifies a resource brush is written with its key and found again after loading.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ResourceBrushWritesKey()
    {
        var button = new Button();
        button.Resources.Add(BrushKey, Brushes.Green);

        var xaml = XamlWriter.Save(button);
        var loaded = (Button)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("<SolidColorBrush x:Key=\"brush\">#FF008000</SolidColorBrush>");
        await Assert.That(((SolidColorBrush)loaded.Resources[BrushKey]).Color).IsEqualTo(Colors.Green);
    }

    /// <summary>Verifies a type key is written as an x:Type extension.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TypeKeyIsWrittenAsTypeExtension()
    {
        var button = new Button();
        button.Resources.Add(typeof(Button), new Style(typeof(Button)));

        var xaml = XamlWriter.Save(button);
        var loaded = (Button)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("x:Key=\"{x:Type Button}\"");
        await Assert.That(loaded.Resources.Contains(typeof(Button))).IsTrue();
    }

    /// <summary>Verifies a style with a setter and a trigger loads back with the same setters and triggers.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task StyleWithSettersAndTriggersRoundTrips()
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, SetterWidth));
        var trigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        style.Triggers.Add(trigger);
        var button = new Button();
        button.Resources.Add("style", style);

        var xaml = XamlWriter.Save(button);
        var loaded = (Style)((Button)XamlReader.Parse(xaml)).Resources["style"];

        await Assert.That(xaml).Contains("<Setter Property=\"FrameworkElement.Width\">");
        await Assert.That(xaml).Contains("<Trigger Property=\"UIElement.IsMouseOver\">");
        await Assert.That(loaded.TargetType).IsEqualTo(typeof(Button));
        await Assert.That(loaded.Setters.Count).IsEqualTo(1);
        var setter = (Setter)loaded.Setters[0];
        await Assert.That(setter.Property).IsEqualTo(FrameworkElement.WidthProperty);
        await Assert.That(setter.Value).IsEqualTo(SetterWidth);
        await Assert.That(loaded.Triggers.Count).IsEqualTo(1);
        var loadedTrigger = (Trigger)loaded.Triggers[0];
        await Assert.That(loadedTrigger.Property).IsEqualTo(UIElement.IsMouseOverProperty);
        await Assert.That((bool)loadedTrigger.Value).IsTrue();
        await Assert.That(((Setter)loadedTrigger.Setters[0]).Property).IsEqualTo(Control.BackgroundProperty);
    }

    /// <summary>Verifies a dynamic resource reference is kept in expression mode and resolved in value mode.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DynamicResourceIsKeptInExpressionMode()
    {
        var button = new Button();
        button.Resources.Add(WidthKey, ResourceWidth);
        button.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);

        var expression = Save(button, XamlWriterMode.Expression);
        var value = Save(button, XamlWriterMode.Value);

        await Assert.That(expression).Contains("Width=\"{DynamicResource width}\"");
        await Assert.That(value).Contains("Width=\"42\"");
        await Assert.That(value).DoesNotContain("DynamicResource");
    }

    /// <summary>Verifies a binding is written by its current value in both modes, because its expression has no markup extension converter.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task BindingIsWrittenByValue()
    {
        var text = new TextBlock();
        _ = BindingOperations.SetBinding(text, TextBlock.TextProperty, new Binding { Source = "bound", Mode = BindingMode.OneTime });

        var expression = Save(text, XamlWriterMode.Expression);
        var value = Save(text, XamlWriterMode.Value);

        await Assert.That(value).Contains("bound");
        await Assert.That(value).DoesNotContain("Binding");
        await Assert.That(expression).IsEqualTo(value);
    }

    /// <summary>Verifies the visual tree of a control template is written with its template binding.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ControlTemplateWritesVisualTree()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var template = new ControlTemplate(typeof(Button)) { VisualTree = border };

        var expression = Save(template, XamlWriterMode.Expression);

        await Assert.That(expression).Contains("<ControlTemplate TargetType=\"Button\"");
        await Assert.That(expression).Contains("<Border Background=\"{TemplateBinding Panel.Background}\" />");
    }

    /// <summary>Saves an element with the given writing mode.</summary>
    /// <param name="element">The element.</param>
    /// <param name="mode">The writing mode.</param>
    /// <returns>The XAML text.</returns>
    private static string Save(object element, XamlWriterMode mode)
    {
        using var text = new StringWriter();
        using (var xml = XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true }))
        {
            XamlWriter.Save(element, new XamlDesignerSerializationManager(xml) { XamlWriterMode = mode });
        }

        return text.ToString();
    }
}
