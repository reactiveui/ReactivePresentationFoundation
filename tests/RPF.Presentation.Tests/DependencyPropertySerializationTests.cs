// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks serialization of actual binding and resource expression origins.</summary>
public sealed class DependencyPropertySerializationTests
{
    /// <summary>The property source path.</summary>
    private const string ValuePath = nameof(Source.Value);

    /// <summary>Gets the actual dependency property identity.</summary>
    private static DependencyProperty WidthProperty => FrameworkElement.WidthProperty;

    /// <summary>An unresolved binding remains a local origin until it is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalUnsetBindingIsSerializableUntilClearedAsync()
    {
        var target = new Element();
        var expression = target.SetBinding(
            FrameworkElement.WidthProperty,
            new Binding(ValuePath) { Source = new Source(), Converter = new UnsetConverter() });
        var assigned = target.Query(FrameworkElement.WidthProperty);
        target.ClearBinding(FrameworkElement.WidthProperty);
        await Assert.That(assigned).IsTrue();
        await Assert.That(target.Query(FrameworkElement.WidthProperty)).IsFalse();
        GC.KeepAlive(expression);
    }

    /// <summary>Template bindings contribute a template layer rather than a local serialization origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateBindingAndStyleDoNotBecomeLocalOriginsAsync()
    {
        const double StyleWidth = 22D;
        var style = new Style(typeof(Element));
        style.Setters.Add(new Setter(WidthProperty, StyleWidth));
        var target = new Element { Style = style };
        var styleOnly = target.Query(WidthProperty);
        var expression = target.SetTemplateBinding(WidthProperty, new(ValuePath) { Source = new Source() });
        var template = target.Query(WidthProperty);
        target.SetValue(WidthProperty, StyleWidth);
        await Assert.That(styleOnly || template).IsFalse();
        await Assert.That(target.Query(WidthProperty)).IsTrue();
        GC.KeepAlive(expression);
    }

    /// <summary>Missing local dynamic resources remain origins; template resources do not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingDynamicResourcesRetainTheirActualOriginAsync()
    {
        var target = new Element();
        target.SetTemplateResourceReference(WidthProperty, "missing-template");
        var template = target.Query(WidthProperty);
        target.SetResourceReference(WidthProperty, "missing-local");
        var local = target.Query(WidthProperty);
        target.ClearValue(WidthProperty);
        await Assert.That(template).IsFalse();
        await Assert.That(local).IsTrue();
        await Assert.That(target.Query(WidthProperty)).IsFalse();
    }

    /// <summary>Replacing and clearing bindings updates serialization ownership immediately.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingBindingWithAValuePreservesOnlyTheCurrentLocalOriginAsync()
    {
        const double AssignedWidth = 33D;
        var target = new Element();
        var expression = target.SetBinding(WidthProperty, new Binding(ValuePath) { Source = new Source() });
        target.SetValue(WidthProperty, AssignedWidth);
        var assigned = target.Query(WidthProperty);
        target.ClearValue(WidthProperty);
        await Assert.That(assigned).IsTrue();
        await Assert.That(target.Query(WidthProperty)).IsFalse();
        GC.KeepAlive(expression);
    }

    /// <summary>Exposes the real inherited serialization hook.</summary>
    private sealed class Element : FrameworkElement
    {
        /// <summary>Queries the base virtual hook.</summary>
        /// <param name="property">The property identity.</param>
        /// <returns>Whether a current local origin exists.</returns>
        internal bool Query(DependencyProperty? property) => ShouldSerializeProperty(dp: property);
    }

    /// <summary>Supplies the instance value consumed by an actual binding.</summary>
    private sealed class Source
    {
        /// <summary>The initial width supplied by the instance binding source.</summary>
        private const double SourceWidth = 11D;

        /// <summary>Gets the source width.</summary>
        public double Value { get; } = SourceWidth;
    }

    /// <summary>Leaves a real binding attached while its latest transfer has no value.</summary>
    private sealed class UnsetConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => DependencyProperty.UnsetValue;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => DependencyProperty.UnsetValue;
    }
}
