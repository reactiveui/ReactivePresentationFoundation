// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Xaml;
using System.Xaml.Schema;
using RPF;

namespace RPF.XamlShouldSerializeIntegration.Tests;

/// <summary>Checks registered serialization lookup through actual XAML invokers.</summary>
public sealed class ShouldSerializeIntegrationTests
{
    /// <summary>The standard invoker discovers the instance serialization hook.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandardInvokerUsesRegisteredMethod()
    {
        XamlShouldSerializeRegistry.Register(typeof(OrdinaryOwner));
        var member = new XamlMember(typeof(OrdinaryOwner).GetProperty(nameof(OrdinaryOwner.Value))!, new XamlSchemaContext());
        await Assert.That(member.Invoker.ShouldSerializeValue(new OrdinaryOwner { Value = true })).IsEqualTo(ShouldSerializeResult.True);
        await Assert.That(member.Invoker.ShouldSerializeValue(new OrdinaryOwner())).IsEqualTo(ShouldSerializeResult.False);
    }

    /// <summary>The WPF invoker discovers a dependency-object serialization hook.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WpfInvokerUsesRegisteredMethod()
    {
        XamlShouldSerializeRegistry.Register(typeof(WpfOwner));
        var contextType = typeof(FrameworkElement).Assembly.GetType("System.Windows.Baml2006.WpfSharedXamlSchemaContext", true)!;
        var instance = contextType.GetProperty("Instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!;
        var context = (XamlSchemaContext)instance.GetValue(null)!;
        var member = context.GetXamlType(typeof(WpfOwner)).GetMember(nameof(WpfOwner.Value))!;
        var owner = new WpfOwner();
        await Assert.That(member.Invoker.ShouldSerializeValue(owner)).IsEqualTo(ShouldSerializeResult.False);
        owner.Value = true;
        await Assert.That(member.Invoker.ShouldSerializeValue(owner)).IsEqualTo(ShouldSerializeResult.True);
    }

    /// <summary>A plain CLR member with a serialization hook.</summary>
    public sealed class OrdinaryOwner
    {
        /// <summary>Gets or sets the serialization decision.</summary>
        public bool Value { get; set; }

        /// <summary>Returns the current serialization decision.</summary>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue() => Value;
    }

    /// <summary>A dependency-property member with a WPF serialization hook.</summary>
    public sealed class WpfOwner : DependencyObject
    {
        /// <summary>The dependency-property identifier.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(bool), typeof(WpfOwner));

        /// <summary>Gets or sets the serialization decision.</summary>
        public bool Value { get => (bool)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Returns the current serialization decision.</summary>
        /// <param name="owner">The object being serialized.</param>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue(DependencyObject owner) => ((WpfOwner)owner).Value;
    }
}
