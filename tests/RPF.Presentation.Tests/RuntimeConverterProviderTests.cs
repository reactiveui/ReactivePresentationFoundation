// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies ordinary runtime conversion continues to observe application TypeDescriptor changes.</summary>
[NotInParallel]
public sealed class RuntimeConverterProviderTests
{
    /// <summary>Uses a late converter provider for both binding conversion and data-trigger literals.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateProviderAppliesToBindingAndDataTrigger()
    {
        var provider = TypeDescriptor.AddAttributes(typeof(ProviderValue), new TypeConverterAttribute(typeof(ProviderConverter)));
        try
        {
            var value = new ProviderValue("ready");
            var text = new TextBlock();
            using var binding = text.SetBinding(TextBlock.TextProperty, new Binding { Source = value });
            await Assert.That(text.Text).IsEqualTo("provider:ready");

            const double ActiveWidth = 37;
            var trigger = new DataTrigger { Binding = new Binding { Source = value }, Value = "ready" };
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
            var style = new Style(typeof(FrameworkElement));
            style.Triggers.Add(trigger);
            var element = new FrameworkElement { Style = style };
            await Assert.That(element.Width).IsEqualTo(ActiveWidth);
            element.Style = null;
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProviderValue));
        }
    }

    /// <summary>Converts the model in both binding and trigger directions.</summary>
    public sealed class ProviderConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is string text ? new ProviderValue(text) : base.ConvertFrom(context, culture, value);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            value is ProviderValue model && destinationType == typeof(string)
                ? $"provider:{model.Text}"
                : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Represents a model whose converter is supplied dynamically.</summary>
    /// <param name="Text">The comparison value.</param>
    public sealed record ProviderValue(string Text);
}
