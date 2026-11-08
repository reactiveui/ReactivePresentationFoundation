// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.XamlSchemaMemberIntegration.Tests;

/// <summary>Exercises registered assignment handlers through real schema types.</summary>
public sealed class XamlSetHandlerRegistrationTests
{
    /// <summary>Registered private static callbacks preserve sender and event data.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredHandlersReceiveAssignments()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(HandlerOwner));
        var owner = new HandlerOwner();
        var type = new XamlSchemaContext().GetXamlType(owner.GetType());
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, new TypeConverter(), "value", null!, CultureInfo.InvariantCulture);
        type.Invoker.SetMarkupExtensionHandler(owner, markup);
        type.Invoker.SetTypeConverterHandler(owner, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
        await Assert.That(ReferenceEquals(owner.MarkupArguments, markup)).IsTrue();
        await Assert.That(ReferenceEquals(owner.ConverterArguments, converter)).IsTrue();
    }

    /// <summary>Inherited attributes bind inherited public static callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredDerivedTypeBindsInheritedHandlers()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(DerivedOwner));
        var owner = new DerivedOwner();
        var type = new XamlSchemaContext().GetXamlType(owner.GetType());
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        type.Invoker.SetMarkupExtensionHandler(owner, markup);
        type.Invoker.SetTypeConverterHandler(owner, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>Empty handler names and absent attributes need no registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyAndAbsentAttributesReturnNull()
    {
        var schema = new XamlSchemaContext();
        var empty = schema.GetXamlType(new EmptyOwner().GetType());
        var absent = schema.GetXamlType(new NoHandlerOwner().GetType());
        await Assert.That(empty.Invoker.SetMarkupExtensionHandler).IsNull();
        await Assert.That(empty.Invoker.SetTypeConverterHandler).IsNull();
        await Assert.That(absent.Invoker.SetMarkupExtensionHandler).IsNull();
        await Assert.That(absent.Invoker.SetTypeConverterHandler).IsNull();
    }

    /// <summary>Invalid names retain delegate binding exceptions after registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidRegisteredHandlerNamesThrow()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(InvalidOwner));
        var type = new XamlSchemaContext().GetXamlType(new InvalidOwner().GetType());
        await Assert.That(() => type.Invoker.SetMarkupExtensionHandler).Throws<ArgumentException>();
        await Assert.That(() => type.Invoker.SetTypeConverterHandler).Throws<ArgumentException>();
    }

    /// <summary>Failed lookups can be retried on the same schema after registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingHandlerRegistrationCanBeRetried()
    {
        var owner = new RetryOwner();
        var type = new XamlSchemaContext().GetXamlType(owner.GetType());
        await Assert.That(() => type.Invoker.SetMarkupExtensionHandler).Throws<InvalidOperationException>();
        await Assert.That(() => type.Invoker.SetTypeConverterHandler).Throws<InvalidOperationException>();
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(RetryOwner));
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        type.Invoker.SetMarkupExtensionHandler(owner, markup);
        type.Invoker.SetTypeConverterHandler(owner, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>Custom attribute providers select registered callbacks by their own names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomAttributeProviderSelectsHandlers()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(ProviderOwner));
        var type = new ProviderXamlType();
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        type.Invoker.SetMarkupExtensionHandler(new ProviderOwner(), markup);
        type.Invoker.SetTypeConverterHandler(new ProviderOwner(), converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>Owns private callbacks.</summary>
    [XamlSetMarkupExtension(nameof(SetMarkup))]
    [XamlSetTypeConverter(nameof(SetConverter))]
    public sealed class HandlerOwner
    {
        /// <summary>Gets the received markup arguments.</summary>
        public XamlSetMarkupExtensionEventArgs? MarkupArguments { get; private set; }

        /// <summary>Gets the received converter arguments.</summary>
        public XamlSetTypeConverterEventArgs? ConverterArguments { get; private set; }

        /// <summary>Records the markup assignment.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The assignment.</param>
        private static void SetMarkup(object sender, XamlSetMarkupExtensionEventArgs args)
        {
            ((HandlerOwner)sender).MarkupArguments = args;
            args.Handled = true;
        }

        /// <summary>Records the converted assignment.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The assignment.</param>
        private static void SetConverter(object sender, XamlSetTypeConverterEventArgs args)
        {
            ((HandlerOwner)sender).ConverterArguments = args;
            args.Handled = true;
        }
    }

    /// <summary>Supplies inherited handler attributes and methods.</summary>
    [XamlSetMarkupExtension(nameof(SetMarkup))]
    [XamlSetTypeConverter(nameof(SetConverter))]
    public class BaseOwner
    {
        /// <summary>Gets or sets whether callbacks handle assignments.</summary>
        public bool HandlesAssignments { get; set; } = true;

        /// <summary>Handles a markup assignment.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The assignment.</param>
        public static void SetMarkup(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is BaseOwner { HandlesAssignments: true };

        /// <summary>Handles a converted assignment.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The assignment.</param>
        public static void SetConverter(object sender, XamlSetTypeConverterEventArgs args) => args.Handled = sender is BaseOwner { HandlesAssignments: true };
    }

    /// <summary>Inherits callback names and methods.</summary>
    public sealed class DerivedOwner : BaseOwner;

    /// <summary>Disables callbacks with empty names.</summary>
    [XamlSetMarkupExtension("")]
    [XamlSetTypeConverter("")]
    public sealed class EmptyOwner
    {
        /// <summary>Gets or sets an assignment target.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Has no callback attributes.</summary>
    public sealed class NoHandlerOwner
    {
        /// <summary>Gets or sets an assignment target.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Refers to methods that do not exist.</summary>
    [XamlSetMarkupExtension("MissingMarkup")]
    [XamlSetTypeConverter("MissingConverter")]
    public sealed class InvalidOwner
    {
        /// <summary>Gets or sets an assignment target.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Registers its inherited callbacks only after a failed lookup.</summary>
    public sealed class RetryOwner : BaseOwner;

    /// <summary>Supplies methods whose names come from a custom provider.</summary>
    public sealed class ProviderOwner
    {
        /// <summary>Gets or sets whether callbacks handle assignments.</summary>
        public bool HandlesAssignments { get; set; } = true;

        /// <summary>Handles a markup assignment.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The assignment.</param>
        public static void SetMarkup(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is ProviderOwner { HandlesAssignments: true };

        /// <summary>Handles a converted assignment.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The assignment.</param>
        public static void SetConverter(object sender, XamlSetTypeConverterEventArgs args) => args.Handled = sender is ProviderOwner { HandlesAssignments: true };
    }

    /// <summary>Overrides schema attribute discovery without changing the underlying type.</summary>
    private sealed class ProviderXamlType() : XamlType(typeof(ProviderOwner), new XamlSchemaContext())
    {
        protected override ICustomAttributeProvider LookupCustomAttributeProvider() => new HandlerAttributeProvider();
    }

    /// <summary>Supplies callback attributes to a schema type.</summary>
    private sealed class HandlerAttributeProvider : ICustomAttributeProvider
    {
        /// <inheritdoc />
        public object[] GetCustomAttributes(bool inherit) =>
            [new XamlSetMarkupExtensionAttribute(nameof(ProviderOwner.SetMarkup)), new XamlSetTypeConverterAttribute(nameof(ProviderOwner.SetConverter))];

        /// <inheritdoc />
        public object[] GetCustomAttributes(Type attributeType, bool inherit)
        {
            if (attributeType == typeof(XamlSetMarkupExtensionAttribute))
            {
                return [new XamlSetMarkupExtensionAttribute(nameof(ProviderOwner.SetMarkup))];
            }

            return attributeType == typeof(XamlSetTypeConverterAttribute)
                ? [new XamlSetTypeConverterAttribute(nameof(ProviderOwner.SetConverter))]
                : [];
        }

        /// <inheritdoc />
        public bool IsDefined(Type attributeType, bool inherit) =>
            attributeType == typeof(XamlSetMarkupExtensionAttribute) || attributeType == typeof(XamlSetTypeConverterAttribute);
    }
}
