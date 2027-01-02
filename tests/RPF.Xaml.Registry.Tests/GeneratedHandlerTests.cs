// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.XamlSchemaMemberAot.Tests;

/// <summary>Checks generated assignment-handler registrations with reflection fallback disabled.</summary>
public sealed class GeneratedHandlerTests
{
    /// <summary>Exact schema owners with inherited handler attributes are registered before lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedDerivedOwnerBindsBothHandlers()
    {
        _ = new XamlSchemaContext().GetXamlType(typeof(DerivedOwner));
        var markup = new XamlSetMarkupExtensionEventArgs();
        var converter = new XamlSetTypeConverterEventArgs();
        XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(DerivedOwner), nameof(BaseOwner.SetMarkup))(this, markup);
        XamlSchemaMemberRegistry.CreateTypeConverterHandler(typeof(DerivedOwner), nameof(BaseOwner.SetConverter))(this, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>A directly constructed descriptor registers its exact attributed owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedConstructorOwnerBindsHandler()
    {
        _ = new XamlType(typeof(ConstructorOwner), new XamlSchemaContext());
        var args = new XamlSetMarkupExtensionEventArgs();
        XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(ConstructorOwner), nameof(BaseOwner.SetMarkup))(this, args);
        await Assert.That(args.Handled).IsTrue();
    }

    /// <summary>Declares assignment handlers inherited by the queried owner.</summary>
    [XamlSetMarkupExtension(nameof(SetMarkup))]
    [XamlSetTypeConverter(nameof(SetConverter))]
    public class BaseOwner
    {
        /// <summary>Gets the owner's name.</summary>
        public string Name => GetType().Name;

        /// <summary>Handles a markup assignment.</summary>
        /// <param name="sender">The assignment target.</param>
        /// <param name="args">The event data.</param>
        public static void SetMarkup(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is not null;

        /// <summary>Handles a converter assignment.</summary>
        /// <param name="sender">The assignment target.</param>
        /// <param name="args">The event data.</param>
        public static void SetConverter(object sender, XamlSetTypeConverterEventArgs args) => args.Handled = sender is not null;
    }

    /// <summary>Inherits the handlers of the base owner.</summary>
    public sealed class DerivedOwner : BaseOwner;

    /// <summary>Inherits a handler for direct descriptor construction.</summary>
    public sealed class ConstructorOwner : BaseOwner;
}
