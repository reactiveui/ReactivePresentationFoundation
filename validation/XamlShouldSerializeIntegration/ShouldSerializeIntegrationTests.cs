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

    /// <summary>A real object reader uses the generated registration for its direct root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectReaderRootUsesGeneratedRegistration()
    {
        using var reader = new XamlObjectReader(new AutomaticOwner());
        var foundValue = false;
        while (reader.Read())
        {
            foundValue |= reader.NodeType == XamlNodeType.StartMember && reader.Member?.Name == nameof(AutomaticOwner.Value);
        }

        await Assert.That(foundValue).IsFalse();
    }

    /// <summary>A real object reader uses generated registration for a stable local root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableReaderRootUsesGeneratedRegistration()
    {
        var owner = new StableAutomaticOwner();
        using var reader = new XamlObjectReader(owner);
        var foundValue = false;
        while (reader.Read())
        {
            foundValue |= reader.NodeType == XamlNodeType.StartMember && reader.Member?.Name == nameof(StableAutomaticOwner.Value);
        }

        await Assert.That(foundValue).IsFalse();
    }

    /// <summary>A nested dictionary works when both serialization fallbacks are disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDictionaryUsesGeneratedRegistrations()
    {
        using var reader = new XamlObjectReader(new OuterOwner
        {
            Child = new InnerOwner { Map = new Dictionary<short, string> { [1] = "nested-value" } },
        });
        var foundValue = false;
        while (reader.Read())
        {
            foundValue |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "nested-value");
        }

        await Assert.That(foundValue).IsTrue();
    }

    /// <summary>Both registration paths follow a stable local root with nested initializers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableNestedDictionaryUsesGeneratedRegistrations()
    {
        var root = new StableOuter { Child = new StableInner { Map = new Dictionary<byte, string> { [1] = "stable-nested" } } };
        await Assert.That(root.Child).IsNotNull();
        using var reader = new XamlObjectReader(root);
        var foundValue = false;
        while (reader.Read())
        {
            foundValue |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "stable-nested");
        }

        await Assert.That(foundValue).IsTrue();
    }

    /// <summary>Both registration paths follow collection initializer elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionInitializerDictionaryUsesGeneratedRegistrations()
    {
        using var reader = new XamlObjectReader(new List<object> { new Dictionary<long, string> { [1] = "collection-nested" } });
        var foundValue = false;
        while (reader.Read())
        {
            foundValue |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "collection-nested");
        }

        await Assert.That(foundValue).IsTrue();
    }

    /// <summary>Both registrations follow an existing collection member initializer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingCollectionMemberUsesGeneratedRegistrations()
    {
        using var reader = new XamlObjectReader(new ExistingCollectionOwner
        {
            Items = { new() { [1] = "existing-collection" } },
        });
        var foundValue = false;
        while (reader.Read())
        {
            foundValue |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "existing-collection");
        }

        await Assert.That(foundValue).IsTrue();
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

    /// <summary>A reader root whose generated registration preserves its serialization hook.</summary>
    public sealed class AutomaticOwner
    {
        /// <summary>The sample member value.</summary>
        private const int SampleValue = 7;

        /// <summary>The serialization threshold.</summary>
        private const int Threshold = 10;

        /// <summary>Gets a value that the serialization hook suppresses.</summary>
        public int Value => SampleValue;

        /// <summary>Checks whether the value should be serialized.</summary>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue() => Value > Threshold;
    }

    /// <summary>A separate root referenced through a stable local.</summary>
    public sealed class StableAutomaticOwner
    {
        /// <summary>Gets whether the value is serialized.</summary>
        public bool Value => false;

        /// <summary>Returns the serialization decision.</summary>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue() => Value;
    }

    /// <summary>A root with an initialized child.</summary>
    public sealed class OuterOwner
    {
        /// <summary>Gets or sets the child.</summary>
        public object Child { get; set; } = new();
    }

    /// <summary>A child with an initialized dictionary.</summary>
    public sealed class InnerOwner
    {
        /// <summary>Gets or sets the nested dictionary.</summary>
        public object Map { get; set; } = new();
    }

    /// <summary>A stable reader root containing a child.</summary>
    public sealed class StableOuter
    {
        /// <summary>Gets or sets the child.</summary>
        public object Child { get; set; } = new();
    }

    /// <summary>A stable reader root's child containing a dictionary.</summary>
    public sealed class StableInner
    {
        /// <summary>Gets or sets the nested dictionary.</summary>
        public object Map { get; set; } = new();
    }

    /// <summary>A root with an existing collection property.</summary>
    public sealed class ExistingCollectionOwner
    {
        /// <summary>Gets the collection initialized by the caller.</summary>
        public List<Dictionary<uint, string>> Items { get; } = [];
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
