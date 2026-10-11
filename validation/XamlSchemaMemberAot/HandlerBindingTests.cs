// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.XamlSchemaMemberAot.Tests;

/// <summary>Checks preserved assignment-handler delegate binding.</summary>
public sealed class HandlerBindingTests
{
    /// <summary>A deliberately absent method name.</summary>
    private const string MissingHandler = "Missing";

    /// <summary>Both delegate signatures select the compatible overload and retain nonpublic methods.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredHandlersBindBySignature()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(HandlerOwner));
        var markup = new XamlSetMarkupExtensionEventArgs();
        var converter = new XamlSetTypeConverterEventArgs();
        XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(HandlerOwner), "Handle")(this, markup);
        XamlSchemaMemberRegistry.CreateTypeConverterHandler(typeof(HandlerOwner), "Handle")(this, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>The CLR binder can select inherited static handlers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredDerivedTypeBindsInheritedHandler()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(DerivedOwner));
        var args = new XamlSetMarkupExtensionEventArgs();
        XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(DerivedOwner), nameof(BaseOwner.Inherited))(this, args);
        await Assert.That(args.Handled).IsTrue();
    }

    /// <summary>Missing names and incompatible signatures retain binder failures after repeated attempts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredHandlersRetainBinderFailures()
    {
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(InvalidOwner));
        await Assert.That(static () => XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(InvalidOwner), MissingHandler)).Throws<ArgumentException>();
        await Assert.That(static () => XamlSchemaMemberRegistry.CreateTypeConverterHandler(typeof(InvalidOwner), MissingHandler)).Throws<ArgumentException>();
        await Assert.That(static () => XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(InvalidOwner), "Wrong")).Throws<ArgumentException>();
        await Assert.That(static () => XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(InvalidOwner), MissingHandler)).Throws<ArgumentException>();
    }

    /// <summary>Schema registration does not silently provide broader handler metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandlerRegistrationIsRequiredAndCanBeRetried()
    {
        XamlSchemaMemberRegistry.Register(typeof(RetryOwner));
        await Assert.That(static () => XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(RetryOwner), nameof(BaseOwner.Inherited))).Throws<InvalidOperationException>();
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(RetryOwner));
        XamlSchemaMemberRegistry.RegisterHandlerType(typeof(RetryOwner));
        var args = new XamlSetMarkupExtensionEventArgs();
        XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(RetryOwner), nameof(BaseOwner.Inherited))(this, args);
        await Assert.That(args.Handled).IsTrue();
    }

    /// <summary>Provides nonpublic overloads matching both assignment delegates.</summary>
    public static class HandlerOwner
    {
        /// <summary>Handles the supplied assignment arguments.</summary>
        /// <param name="sender">The supplied sender.</param>
        /// <param name="args">The assignment arguments.</param>
        internal static void Handle(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is not null;

        /// <summary>Handles the supplied assignment arguments.</summary>
        /// <param name="sender">The supplied sender.</param>
        /// <param name="args">The assignment arguments.</param>
        internal static void Handle(object sender, XamlSetTypeConverterEventArgs args) => args.Handled = sender is not null;
    }

    /// <summary>Provides an incompatible handler signature.</summary>
    public static class InvalidOwner
    {
        /// <summary>Handles the supplied assignment arguments.</summary>
        /// <param name="sender">The supplied sender.</param>
        /// <param name="args">The assignment arguments.</param>
        internal static void Wrong(int sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender != 0;
    }

    /// <summary>Provides an inherited static handler.</summary>
    public class BaseOwner
    {
        /// <summary>Gets the concrete owner name.</summary>
        public string Name => GetType().Name;

        /// <summary>Handles a markup extension assignment.</summary>
        /// <param name="sender">The target object.</param>
        /// <param name="args">The assignment arguments.</param>
        public static void Inherited(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is not null;
    }

    /// <summary>Inherits its assignment handler.</summary>
    public sealed class DerivedOwner : BaseOwner;

    /// <summary>Receives registration after a failed lookup.</summary>
    public sealed class RetryOwner : BaseOwner;
}
