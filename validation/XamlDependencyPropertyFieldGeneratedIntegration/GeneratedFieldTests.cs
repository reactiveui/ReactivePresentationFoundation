// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.XamlDependencyPropertyFieldGeneratedIntegration.Tests;

/// <summary>Checks generated field registration through a real XAML writer.</summary>
public sealed class GeneratedFieldTests
{
    /// <summary>A direct schema lookup registers the target's dependency-property field.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterExposesGeneratedDependencyProperty()
    {
        var schema = new XamlSchemaContext();
        var ownerType = schema.GetXamlType(typeof(Owner));
        var extensionType = schema.GetXamlType(typeof(CaptureExtension));
        var target = new Owner();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = target });
        writer.WriteStartObject(ownerType);
        writer.WriteStartMember(ownerType.GetMember(nameof(Owner.Value)));
        writer.WriteStartObject(extensionType);
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(target.Value).IsSameReferenceAs(Owner.ValueProperty);
    }

    /// <summary>A constructed writer root receives registration without a static schema type lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterExposesConstructedRootProperty()
    {
        var settings = new XamlObjectWriterSettings { RootObjectInstance = new RootOwner() };
        var target = (RootOwner)settings.RootObjectInstance;
        var schema = new XamlSchemaContext();
        var ownerType = schema.GetXamlType(target.GetType());
        var extensionType = schema.GetXamlType(typeof(CaptureExtension));
        using var writer = new XamlObjectWriter(schema, settings);
        writer.WriteStartObject(ownerType);
        writer.WriteStartMember(ownerType.GetMember(nameof(RootOwner.Value)));
        writer.WriteStartObject(extensionType);
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(target.Value).IsSameReferenceAs(RootOwner.ValueProperty);
    }

    /// <summary>A root whose exact type is inferred from its construction.</summary>
    public sealed class RootOwner : DependencyObject
    {
        /// <summary>Identifies the target property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(RootOwner));

        /// <summary>Gets or sets the target value.</summary>
        public object Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>A dependency object used as a writer target.</summary>
    public sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the target property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(Owner));

        /// <summary>Gets or sets the target value.</summary>
        public object Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>Returns the target property from the writer service.</summary>
    public sealed class CaptureExtension : MarkupExtension
    {
        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) =>
            ((IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!).TargetProperty;
    }
}
