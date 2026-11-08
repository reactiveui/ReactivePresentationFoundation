// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.XamlSchemaMemberIntegration.Tests;

/// <summary>Exercises generated handler registration through the real schema.</summary>
public sealed class GeneratedXamlHandlerTests
{
    /// <summary>A statically queried derived owner receives its inherited assignment handlers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedRegistrationBindsInheritedHandlers()
    {
        var schemaType = new XamlSchemaContext().GetXamlType(typeof(DerivedOwner));
        var owner = new DerivedOwner();
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        schemaType.Invoker.SetMarkupExtensionHandler(owner, markup);
        schemaType.Invoker.SetTypeConverterHandler(owner, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>A directly constructed real descriptor uses generated handler metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedConstructorRegistrationBindsHandlers()
    {
        var schemaType = new XamlType(typeof(ConstructorOwner), new XamlSchemaContext());
        var owner = new ConstructorOwner();
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        schemaType.Invoker.SetMarkupExtensionHandler(owner, markup);
        schemaType.Invoker.SetTypeConverterHandler(owner, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>A descriptor derived with a primary constructor receives its owner's handler metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedPrimaryBaseRegistrationBindsHandler()
    {
        var schemaType = new PrimaryDescriptor();
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        schemaType.Invoker.SetMarkupExtensionHandler(new PrimaryOwner(), markup);
        await Assert.That(markup.Handled).IsTrue();
    }

    /// <summary>Declares inherited assignment handlers.</summary>
    [XamlSetMarkupExtension(nameof(SetMarkup))]
    [XamlSetTypeConverter(nameof(SetConverter))]
    public class BaseOwner
    {
        /// <summary>Gets or sets whether the handlers accept the assignment.</summary>
        public bool Accept { get; set; } = true;

        /// <summary>Handles a markup assignment.</summary>
        /// <param name="sender">The assignment target.</param>
        /// <param name="args">The event data.</param>
        public static void SetMarkup(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is BaseOwner { Accept: true };

        /// <summary>Handles a converted assignment.</summary>
        /// <param name="sender">The assignment target.</param>
        /// <param name="args">The event data.</param>
        public static void SetConverter(object sender, XamlSetTypeConverterEventArgs args) => args.Handled = sender is BaseOwner { Accept: true };
    }

    /// <summary>Inherits the assignment handlers of the base owner.</summary>
    public sealed class DerivedOwner : BaseOwner;

    /// <summary>Inherits assignment handlers for a directly constructed descriptor.</summary>
    public sealed class ConstructorOwner : BaseOwner;

    /// <summary>Inherits a handler for the derived descriptor.</summary>
    public sealed class PrimaryOwner : BaseOwner;

    /// <summary>Names its owner through a primary-constructor base call.</summary>
    private sealed class PrimaryDescriptor() : XamlType(typeof(PrimaryOwner), new XamlSchemaContext());
}
