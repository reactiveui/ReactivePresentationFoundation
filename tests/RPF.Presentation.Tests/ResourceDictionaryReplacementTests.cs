// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that elements that already exist show the values of a merged dictionary that was replaced, added or removed.</summary>
[NotInParallel] // Resource mutations in other fixtures invalidate the process-wide resource generation.
public sealed class ResourceDictionaryReplacementTests
{
    /// <summary>The key of the width every scenario reads.</summary>
    private const string WidthKey = "replace-width";

    /// <summary>The key of the brush every scenario reads.</summary>
    private const string BrushKey = "replace-brush";

    /// <summary>The width of the first dictionary.</summary>
    private const double FirstWidth = 11D;

    /// <summary>The width of the second dictionary.</summary>
    private const double SecondWidth = 22D;

    /// <summary>The width of the third dictionary.</summary>
    private const double ThirdWidth = 33D;

    /// <summary>A dynamic reference of an element follows a replaced merged dictionary of its parent, and a static value keeps the old value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceOfAnElementFollowsAReplacedMergedDictionary()
    {
        var root = new StackPanel();
        root.Resources.MergedDictionaries.Add(Widths(FirstWidth));
        var dynamic = new Border();
        dynamic.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        var statik = new Border();
        _ = root.Children.Add(dynamic);
        _ = root.Children.Add(statik);
        statik.Width = (double)statik.FindResource(WidthKey);
        await Assert.That(dynamic.Width).IsEqualTo(FirstWidth);
        root.Resources.MergedDictionaries[0] = Widths(SecondWidth);
        await Assert.That(dynamic.Width).IsEqualTo(SecondWidth);
        await Assert.That(statik.Width).IsEqualTo(FirstWidth);
        root.Resources.MergedDictionaries.Add(Widths(ThirdWidth));
        await Assert.That(dynamic.Width).IsEqualTo(ThirdWidth);
        root.Resources.MergedDictionaries.RemoveAt(1);
        await Assert.That(dynamic.Width).IsEqualTo(SecondWidth);
        root.Resources.MergedDictionaries.Clear();
        await Assert.That(statik.Width).IsEqualTo(FirstWidth);
    }

    /// <summary>The setters and the trigger setters of a style, and a template binding to a property that such a setter sets, follow a replaced dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleSettersTriggersAndTemplateBindingsFollowAReplacedDictionary()
    {
        var chrome = new FrameworkElementFactory(typeof(Border), "Chrome");
        chrome.SetBinding(FrameworkElement.WidthProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent, Path = new(FrameworkElement.WidthProperty) });
        chrome.SetBinding(FrameworkElement.HeightProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent, Path = new(FrameworkElement.HeightProperty) });
        var template = new ControlTemplate(typeof(Control)) { VisualTree = chrome };
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(WidthKey)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(WidthKey)));
        style.Triggers.Add(trigger);
        var root = new StackPanel();
        root.Resources.MergedDictionaries.Add(Widths(FirstWidth));
        var control = new Control { Style = style, IsEnabled = false };
        _ = root.Children.Add(control);
        _ = control.ApplyTemplate();
        var part = (Border)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(part.Width).IsEqualTo(FirstWidth);
        await Assert.That(part.Height).IsEqualTo(FirstWidth);
        root.Resources.MergedDictionaries[0] = Widths(SecondWidth);
        await Assert.That(control.Width).IsEqualTo(SecondWidth);
        await Assert.That(control.Height).IsEqualTo(SecondWidth);
        await Assert.That(part.Width).IsEqualTo(SecondWidth);
        await Assert.That(part.Height).IsEqualTo(SecondWidth);
    }

    /// <summary>A dynamic reference in an expanded template follows a replaced dictionary of the application scope, of the element and of the template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateReferencesFollowAReplacedDictionary()
    {
        var chrome = new FrameworkElementFactory(typeof(Border), "Chrome");
        chrome.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        var template = new ControlTemplate(typeof(Control)) { VisualTree = chrome };
        template.Resources.MergedDictionaries.Add(new());
        var root = new StackPanel();
        root.Resources.MergedDictionaries.Add(Widths(FirstWidth));
        var control = new Control { Template = template };
        _ = root.Children.Add(control);
        _ = control.ApplyTemplate();
        var part = (Border)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(part.Width).IsEqualTo(FirstWidth);
        root.Resources.MergedDictionaries[0] = Widths(SecondWidth);
        await Assert.That(part.Width).IsEqualTo(SecondWidth);
        template.Resources.MergedDictionaries[0] = Widths(ThirdWidth);
        await Assert.That(part.Width).IsEqualTo(ThirdWidth);
        template.Resources.MergedDictionaries[0] = new();
        await Assert.That(part.Width).IsEqualTo(SecondWidth);
    }

    /// <summary>An implicit style found through a replaced dictionary is selected again, and the new style sets its values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitStyleOfAReplacedDictionaryIsSelectedAgain()
    {
        var root = new StackPanel();
        root.Resources.MergedDictionaries.Add(ImplicitStyle(FirstWidth));
        var button = new Button();
        _ = root.Children.Add(button);
        await Assert.That(button.Width).IsEqualTo(FirstWidth);
        root.Resources.MergedDictionaries[0] = ImplicitStyle(SecondWidth);
        await Assert.That(button.Width).IsEqualTo(SecondWidth);
        root.Resources.MergedDictionaries.Clear();
        await Assert.That(double.IsNaN(button.Width)).IsTrue();
        root.Resources.MergedDictionaries.Add(ImplicitStyle(ThirdWidth));
        await Assert.That(button.Width).IsEqualTo(ThirdWidth);
    }

    /// <summary>A reference that reads a brush of a replaced dictionary shows the brush of the new dictionary, in an element below an unrelated panel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrushReferenceBelowAnUnrelatedPanelFollowsAReplacedDictionary()
    {
        var root = new StackPanel();
        root.Resources.MergedDictionaries.Add(new ResourceDictionary { [BrushKey] = Brushes.Red });
        var inner = new DockPanel();
        var border = new Border();
        border.SetResourceReference(Border.BackgroundProperty, BrushKey);
        _ = inner.Children.Add(border);
        _ = root.Children.Add(inner);
        await Assert.That(border.Background).IsEqualTo(Brushes.Red);
        root.Resources.MergedDictionaries[0] = new ResourceDictionary { [BrushKey] = Brushes.Blue };
        await Assert.That(border.Background).IsEqualTo(Brushes.Blue);
    }

    /// <summary>Creates a dictionary that holds a width.</summary>
    /// <param name="width">The width.</param>
    /// <returns>The dictionary.</returns>
    private static ResourceDictionary Widths(double width) => new() { [WidthKey] = width };

    /// <summary>Creates a dictionary that holds an implicit button style with a width.</summary>
    /// <param name="width">The width of the style.</param>
    /// <returns>The dictionary.</returns>
    private static ResourceDictionary ImplicitStyle(double width)
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, width));
        return new() { [typeof(Button)] = style };
    }
}
