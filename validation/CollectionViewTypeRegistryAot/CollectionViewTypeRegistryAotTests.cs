// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using RPF;

namespace RPF.CollectionViewTypeRegistryAot.Tests;

/// <summary>Checks the source-linked collection-view registration path under Native AOT.</summary>
public sealed class CollectionViewTypeRegistryAotTests
{
    /// <summary>The explicit struct constructor's marker.</summary>
    private const int StructMarker = 42;

    /// <summary>Registered interfaces and constructors retain the exact inference results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredTypesResolveWithoutReflectionFallback()
    {
        await Assert.That(CollectionViewTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<Item>));
        CollectionViewTypeRegistry.RegisterCollectionType(typeof(ArrayList));
        CollectionViewTypeRegistry.RegisterItemType(typeof(Item));
        CollectionViewTypeRegistry.RegisterItemType(typeof(NoDefault));
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<Item>))).IsEqualTo(typeof(Item));
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(ArrayList))).IsNull();
        var constructor = CollectionViewTypeRegistry.ResolveItemConstructor(typeof(Item));
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.Invoke(null)).IsTypeOf<Item>();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(NoDefault))).IsNull();
    }

    /// <summary>Missing source and item registrations remain distinguishable and retryable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationsCanBeAdded()
    {
        await Assert.That(static () => CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<LateItem>))).Throws<InvalidOperationException>();
        CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<LateItem>));
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<LateItem>))).IsEqualTo(typeof(LateItem));
        await Assert.That(static () => CollectionViewTypeRegistry.ResolveItemConstructor(typeof(LateItem))).Throws<InvalidOperationException>();
        CollectionViewTypeRegistry.RegisterItemType(typeof(LateItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(LateItem))).IsNotNull();
    }

    /// <summary>Custom item contracts and value-type constructors retain WPF's reflection rules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTypeAndValueTypeRulesRemainIntact()
    {
        CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<CustomItem>));
        CollectionViewTypeRegistry.RegisterItemType(typeof(ImplicitStruct));
        CollectionViewTypeRegistry.RegisterItemType(typeof(ExplicitStruct));
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<CustomItem>))).IsNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(ImplicitStruct))).IsNull();
        var constructor = CollectionViewTypeRegistry.ResolveItemConstructor(typeof(ExplicitStruct));
        await Assert.That(constructor).IsNotNull();
        await Assert.That(((ExplicitStruct)constructor!.Invoke(null)).Value).IsEqualTo(StructMarker);
    }

    /// <summary>A value type with an explicit public constructor.</summary>
    public readonly record struct ExplicitStruct
    {
        /// <summary>Initializes a new instance of the <see cref="ExplicitStruct"/> struct.</summary>
        public ExplicitStruct() => Value = StructMarker;

        /// <summary>Gets the constructor marker.</summary>
        public int Value { get; }
    }

    /// <summary>A value type with only the implicit default initialization.</summary>
    /// <param name="Value">A marker for the positional constructor.</param>
    public readonly record struct ImplicitStruct(int Value);

    /// <summary>A constructible item.</summary>
    public sealed class Item
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item used for late registration.</summary>
    public sealed class LateItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item without a public default constructor.</summary>
    public sealed class NoDefault
    {
        /// <summary>Initializes a new instance of the <see cref="NoDefault"/> class.</summary>
        /// <param name="value">The required argument.</param>
        public NoDefault(int value) => _ = value;
    }

    /// <summary>An item whose runtime type comes from a custom provider.</summary>
    public sealed class CustomItem : ICustomTypeProvider
    {
        /// <inheritdoc/>
        public Type GetCustomType() => typeof(Item);
    }
}
