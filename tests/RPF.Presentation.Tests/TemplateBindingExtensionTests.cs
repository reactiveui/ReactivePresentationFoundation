// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the template binding markup extension, expression and converters.</summary>
public sealed class TemplateBindingExtensionTests
{
    /// <summary>The extension requires a property before it can provide a value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProvideValueRequiresProperty()
    {
        var extension = new TemplateBindingExtension();
        await Assert.That(() => extension.ProvideValue(null!)).Throws<InvalidOperationException>();
        await Assert.That(static () => new TemplateBindingExtension(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => extension.Property = null!).Throws<ArgumentNullException>();
        await Assert.That(() => extension.Converter = null!).Throws<ArgumentNullException>();
    }

    /// <summary>The produced expression exposes the originating extension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProvideValueReturnsExpressionForExtension()
    {
        var extension = new TemplateBindingExtension(Control.BackgroundProperty);
        var expression = (TemplateBindingExpression)extension.ProvideValue(null!);
        await Assert.That(expression.TemplateBindingExtension).IsSameReferenceAs(extension);
    }

    /// <summary>The converters round-trip to the descriptors WPF reports.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertersDescribeTheirTargets()
    {
        var extension = new TemplateBindingExtension(Control.BackgroundProperty);
        var extensionConverter = new TemplateBindingExtensionConverter();
        await Assert.That(extensionConverter.CanConvertTo(null, typeof(InstanceDescriptor))).IsTrue();
        var descriptor = (InstanceDescriptor)extensionConverter.ConvertTo(null, null, extension, typeof(InstanceDescriptor))!;
        var arguments = new object[1];
        descriptor.Arguments.CopyTo(arguments, 0);
        await Assert.That(arguments[0]).IsSameReferenceAs(Control.BackgroundProperty);
        await Assert.That(() => extensionConverter.ConvertTo(null, null, new(), typeof(InstanceDescriptor))).Throws<ArgumentException>();

        var expression = (TemplateBindingExpression)extension.ProvideValue(null!);
        var expressionConverter = new TemplateBindingExpressionConverter();
        await Assert.That(expressionConverter.CanConvertTo(null, typeof(MarkupExtension))).IsTrue();
        await Assert.That(expressionConverter.ConvertTo(null, null, expression, typeof(MarkupExtension))).IsSameReferenceAs(extension);
        await Assert.That(() => expressionConverter.ConvertTo(null, null, new(), typeof(MarkupExtension))).Throws<ArgumentException>();
    }

    /// <summary>Assigning the expression to a templated element binds to the owner with the converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AssignedExpressionBindsToTemplatedParent()
    {
        var red = Brushes.Red;
        var border = new Border();
        var extension = new TemplateBindingExtension(Control.BackgroundProperty);
        border.SetValue(Border.BackgroundProperty, extension.ProvideValue(null!));
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => border };
        var owner = new Control { Template = template, Background = red };
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        await Assert.That(border.Background).IsSameReferenceAs(red);
        owner.Background = Brushes.Blue;
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Blue);
    }
}
