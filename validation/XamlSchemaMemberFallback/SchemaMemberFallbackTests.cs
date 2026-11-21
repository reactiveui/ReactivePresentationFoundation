// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;
using RPF;

namespace RPF.XamlSchemaMemberFallback.Tests;

/// <summary>Checks the default schema reflection path.</summary>
public sealed class SchemaMemberFallbackTests
{
    /// <summary>Unregistered handler types bind through the default reflection path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredHandlersBindByDefault()
    {
        var markup = new XamlSetMarkupExtensionEventArgs();
        var converter = new XamlSetTypeConverterEventArgs();
        XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(typeof(HandlerOwner), nameof(HandlerOwner.Handle))(this, markup);
        XamlSchemaMemberRegistry.CreateTypeConverterHandler(typeof(HandlerOwner), nameof(HandlerOwner.Handle))(this, converter);
        await Assert.That(markup.Handled).IsTrue();
        await Assert.That(converter.Handled).IsTrue();
    }

    /// <summary>Unregistered public members remain discoverable by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReflectionIsEnabledByDefault()
    {
        await Assert.That(XamlSchemaMemberRegistry.ReflectionFallbackEnabled).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetProperties(typeof(Owner), BindingFlags.Public | BindingFlags.Instance), static item => item.Name == nameof(Owner.Value))).IsTrue();
        await Assert.That(XamlSchemaMemberRegistry.GetPublicConstructors(typeof(Owner)).Length).IsEqualTo(1);
        await Assert.That(XamlSchemaMemberRegistry.GetParameterlessConstructor(typeof(Owner), BindingFlags.Public | BindingFlags.Instance) is not null).IsTrue();
        await Assert.That(XamlSchemaMemberRegistry.CreateInstance(typeof(Owner), []) is Owner).IsTrue();
    }

    /// <summary>Unregistered factory methods retain the normal reflection lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredFactoryMethodsRemainDiscoverable()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
        const int overloadCount = 2;
        var factory = XamlSchemaMemberRegistry.GetParameterlessMethod(typeof(FactoryOwner), nameof(FactoryOwner.Create), flags);
        await Assert.That(factory!.Invoke(null, null)).IsEqualTo(Environment.NewLine);
        await Assert.That(XamlSchemaMemberRegistry.GetNamedMethods(typeof(FactoryOwner), nameof(FactoryOwner.Create), flags).Length).IsEqualTo(overloadCount);
    }

    /// <summary>Declares assignment handlers without registry registration.</summary>
    public static class HandlerOwner
    {
        /// <summary>Handles a markup assignment.</summary>
        /// <param name="sender">The assignment target.</param>
        /// <param name="args">The assignment arguments.</param>
        internal static void Handle(object sender, XamlSetMarkupExtensionEventArgs args) => args.Handled = sender is not null;

        /// <summary>Handles a converter assignment.</summary>
        /// <param name="sender">The assignment target.</param>
        /// <param name="args">The assignment arguments.</param>
        internal static void Handle(object sender, XamlSetTypeConverterEventArgs args) => args.Handled = sender is not null;
    }

    /// <summary>An unregistered factory owner.</summary>
    public static class FactoryOwner
    {
        /// <summary>Creates the default value.</summary>
        /// <returns>The marker.</returns>
        public static string Create() => Environment.NewLine;

        /// <summary>Returns the supplied value.</summary>
        /// <param name="value">The marker.</param>
        /// <returns>The supplied value.</returns>
        public static string Create(string value) => value;
    }

    /// <summary>An unregistered owner.</summary>
    public sealed class Owner
    {
        /// <summary>Gets or sets a value.</summary>
        public int Value { get; set; }
    }
}
