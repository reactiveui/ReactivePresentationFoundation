// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a resource reference as the value of a style setter is resolved for each element the style applies to, as in WPF.</summary>
public sealed class StyleSetterResourceTests
{
    /// <summary>The key of the brush resource.</summary>
    private const string BrushKey = "accent";

    /// <summary>The name of the element of the control template.</summary>
    private const string PartName = "part";

    /// <summary>Verifies elements that share a style each find the resource from their own place in the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachElementFindsItsOwnResource()
    {
        var style = CreateStyle();
        var own = new Border { Style = style };
        own.Resources[BrushKey] = Brushes.Red;
        var inherited = new Border { Style = style };
        var parent = new StackPanel();
        parent.Resources[BrushKey] = Brushes.Blue;
        _ = parent.Children.Add(inherited);

        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(own.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(inherited.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Verifies the value follows the resource: a missing or unsuitable resource gives the default, a replaced one the new value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueFollowsTheResource()
    {
        var border = new Border { Style = CreateStyle() };
        var missing = border.Background;

        border.Resources[BrushKey] = Brushes.Red;
        var added = border.Background;
        border.Resources[BrushKey] = Brushes.Blue;
        var replaced = border.Background;
        border.Resources[BrushKey] = BrushKey;

        await Assert.That(missing).IsNull();
        await Assert.That(added).IsSameReferenceAs(Brushes.Red);
        await Assert.That(replaced).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(border.Background).IsNull();
    }

    /// <summary>Verifies a system resource key is resolved to the system value, and a local value still takes precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemKeysAreResolved()
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        var border = new Border { Style = style };
        var system = border.Background;

        border.Background = Brushes.Yellow;

        await Assert.That(system).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Yellow);
    }

    /// <summary>Verifies the setter of a style trigger can refer to a resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerSetterCanReferToAResource()
    {
        var style = new Style(typeof(Border));
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(BrushKey)));
        style.Triggers.Add(disabled);
        var border = new Border { Style = style };
        border.Resources[BrushKey] = Brushes.Red;
        var enabled = border.Background;

        border.IsEnabled = false;

        await Assert.That(enabled).IsNull();
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>
    /// Verifies the setter of a trigger of a control template can refer to a resource: the named element finds it while the trigger is
    /// active, and follows the resource when it is replaced.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateTriggerSetterCanReferToAResource()
    {
        var part = new Border { Name = PartName };
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => part };
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(BrushKey), PartName));
        template.Triggers.Add(disabled);
        var control = new Control { Template = template };
        control.Resources[BrushKey] = Brushes.Red;
        _ = control.ApplyTemplate();
        var enabled = part.Background;

        control.IsEnabled = false;
        var triggered = part.Background;
        control.Resources[BrushKey] = Brushes.Blue;
        var replaced = part.Background;
        control.IsEnabled = true;

        await Assert.That(enabled).IsNull();
        await Assert.That(triggered).IsSameReferenceAs(Brushes.Red);
        await Assert.That(replaced).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(part.Background).IsNull();
    }

    /// <summary>Verifies a setter without a resource key is rejected when the style is sealed, and a content element finds the resource of a setter from its own place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeylessReferenceIsRejectedAndContentElementsResolveReferences()
    {
        var keyless = new Style(typeof(Border));
        keyless.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension()));
        var forContent = new Style(typeof(Paragraph));
        forContent.Setters.Add(new Setter(FrameworkContentElement.TagProperty, new DynamicResourceExtension(BrushKey)));
        var paragraph = new Paragraph();
        paragraph.Resources[BrushKey] = Brushes.Red;
        paragraph.Style = forContent;
        var resolved = paragraph.Tag;
        var withoutResource = new Paragraph { Style = forContent }.Tag;

        await Assert.That(keyless.Seal).Throws<InvalidOperationException>();
        await Assert.That(resolved).IsSameReferenceAs(Brushes.Red);
        await Assert.That(withoutResource).IsNull();
    }

    /// <summary>Creates a style for borders whose background refers to the brush resource.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStyle()
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(BrushKey)));
        return style;
    }
}
