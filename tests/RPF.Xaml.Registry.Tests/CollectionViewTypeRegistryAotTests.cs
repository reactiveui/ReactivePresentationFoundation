// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using RPF;

namespace RPF.CollectionViewTypeRegistryAot.Tests;

/// <summary>Checks the source-linked collection-view registration path with reflection fallback disabled.</summary>
public sealed class CollectionViewTypeRegistryAotTests
{
    /// <summary>The explicit struct constructor's marker.</summary>
    private const int StructMarker = 42;

    /// <summary>Directly constructed sources and their possible item constructors are generated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedSourceAndItemRegistrationsWork()
    {
        _ = new ListCollectionView(new List<GeneratedItem>());
        _ = new ListCollectionView(new List<GeneratedNoDefault>());
        _ = new ListCollectionView(new ArrayList { new GeneratedRepresentative() });
        _ = new ListCollectionView(new ArrayList { new int?(StructMarker) });
        _ = new ListCollectionView(new LongList { new int?(StructMarker) });
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedItem>))).IsEqualTo(typeof(GeneratedItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedItem))!.Invoke(null)).IsTypeOf<GeneratedItem>();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedNoDefault))).IsNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedRepresentative))).IsNotNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(int))).IsNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(long))).IsNull();
    }

    /// <summary>Direct default-view and source-property inputs are registered for AOT.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedDefaultViewSourceRegistrationsWork()
    {
        _ = CollectionViewSource.GetDefaultView(new List<GeneratedDefaultItem>());
        _ = new CollectionViewSource { Source = new List<GeneratedSourceItem>() };
        _ = new ItemsControl { ItemsSource = new List<GeneratedControlItem>() };
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedDefaultItem>))).IsEqualTo(typeof(GeneratedDefaultItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedDefaultItem))).IsNotNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedSourceItem>))).IsEqualTo(typeof(GeneratedSourceItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedSourceItem))).IsNotNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedControlItem>))).IsEqualTo(typeof(GeneratedControlItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedControlItem))).IsNotNull();
    }

    /// <summary>Direct binding source and data-context lists have generated AOT registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedBindingSourceRegistrationsWork()
    {
        _ = new Binding { Source = new List<GeneratedBindingItem>() };
        _ = new FrameworkElement { DataContext = new List<GeneratedContextItem>() };
        _ = new FrameworkContentElement { DataContext = new List<GeneratedContentContextItem>() };
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedBindingItem>))).IsEqualTo(typeof(GeneratedBindingItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedBindingItem))).IsNotNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedContextItem>))).IsEqualTo(typeof(GeneratedContextItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedContextItem))).IsNotNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedContentContextItem>))).IsEqualTo(typeof(GeneratedContentContextItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedContentContextItem))).IsNotNull();
    }

    /// <summary>A stable local source and alias have generated AOT registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedLocalSourceRegistrationsWork()
    {
        var source = new List<GeneratedLocalItem>();
        var alias = source;
        _ = new ListCollectionView(alias);
        await Assert.That(source.Count).IsEqualTo(0);
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(List<GeneratedLocalItem>))).IsEqualTo(typeof(GeneratedLocalItem));
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(GeneratedLocalItem))).IsNotNull();
    }

    /// <summary>A nullable value-type source registers the type produced by boxing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedNullableLocalRegistersBoxedSource()
    {
        var value = new NullableList?(default);
        await Assert.That(value.HasValue).IsTrue();
        IList source = value;
        _ = new ListCollectionView(source);
        await Assert.That(source.GetType()).IsEqualTo(typeof(NullableList));
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(source.GetType())).IsNull();
    }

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

    /// <summary>An item whose metadata is generated from a direct typed source.</summary>
    public sealed class GeneratedItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item with no default constructor.</summary>
    public sealed class GeneratedNoDefault
    {
        /// <summary>Initializes a new instance of the <see cref="GeneratedNoDefault"/> class.</summary>
        /// <param name="value">The required argument.</param>
        public GeneratedNoDefault(int value) => _ = value;
    }

    /// <summary>An item inferred from an untyped source initializer.</summary>
    public sealed class GeneratedRepresentative
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from a default-view call.</summary>
    public sealed class GeneratedDefaultItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from a view source assignment.</summary>
    public sealed class GeneratedSourceItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from an items control assignment.</summary>
    public sealed class GeneratedControlItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from a binding source assignment.</summary>
    public sealed class GeneratedBindingItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered through stable local aliases.</summary>
    public sealed class GeneratedLocalItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from an element data context.</summary>
    public sealed class GeneratedContextItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from a content-element data context.</summary>
    public sealed class GeneratedContentContextItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>Stores numeric initializer values after implicit conversion to long.</summary>
    public sealed class LongList : ArrayList
    {
        /// <summary>Adds a converted value.</summary>
        /// <param name="value">The stored value.</param>
        public void Add(long? value) => _ = base.Add(value);
    }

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
