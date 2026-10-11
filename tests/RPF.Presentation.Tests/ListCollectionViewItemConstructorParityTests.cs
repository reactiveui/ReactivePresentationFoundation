// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's representative type and constructor selection for AddNew.</summary>
[NotInParallel]
public sealed class ListCollectionViewItemConstructorParityTests
{
    /// <summary>A TypeDescriptor provider cannot redirect construction of a representative item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeDescriptorProviderDoesNotRedirectConstruction()
    {
        var item = new Constructible();
        var provider = new RedirectProvider();
        TypeDescriptor.AddProvider(provider, item);
        try
        {
            var view = new ListCollectionView(new ArrayList { item });
            await Assert.That(view.CanAddNew).IsTrue();
            var added = view.AddNew();
            await Assert.That(added).IsTypeOf<Constructible>();
            await Assert.That(provider.Calls).IsEqualTo(0);
            view.CancelNew();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, item);
        }
    }

    /// <summary>A custom-type provider still selects its own construction type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTypeProviderSelectsConstructor()
    {
        var view = new ListCollectionView(new ArrayList { new CustomItem() });
        await Assert.That(view.CanAddNew).IsTrue();
        await Assert.That(view.AddNew()).IsTypeOf<Constructible>();
        view.CancelNew();
    }

    /// <summary>The first known item type retains its constructor result, including a missing constructor.</summary>
    /// <param name="constructible">Whether the first item has a public default constructor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ConstructorResultIsCached(bool constructible)
    {
        var source = new ArrayList { constructible ? new Constructible() : new NoDefault(0) };
        var view = new ListCollectionView(source);
        await Assert.That(view.CanAddNew).IsEqualTo(constructible);
        source[0] = constructible ? new NoDefault(0) : new Constructible();
        await Assert.That(view.CanAddNew).IsEqualTo(constructible);
        if (!constructible)
        {
            return;
        }

        await Assert.That(view.AddNew()).IsTypeOf<Constructible>();
        view.CancelNew();
    }

    /// <summary>No representative type is cached until an item is available.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptySourceCanDiscoverLaterItem()
    {
        var source = new ArrayList();
        var view = new ListCollectionView(source);
        await Assert.That(view.CanAddNew).IsFalse();
        _ = source.Add(new Constructible());
        await Assert.That(view.CanAddNew).IsTrue();
    }

    /// <summary>The representative comes from the filtered view rather than a hidden source item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FilteredViewSuppliesRepresentative()
    {
        var view = new ListCollectionView(new ArrayList { new NoDefault(0), new Constructible() })
        {
            Filter = static item => item is Constructible,
        };
        await Assert.That(view.CanAddNew).IsTrue();
        await Assert.That(view.AddNew()).IsTypeOf<Constructible>();
        view.CancelNew();
    }

    /// <summary>An item with a public parameterless constructor.</summary>
    public sealed class Constructible
    {
        /// <summary>Gets a marker value.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item without a public parameterless constructor.</summary>
    /// <param name="value">The ignored constructor argument.</param>
    public sealed class NoDefault(int value)
    {
        /// <summary>Gets the supplied argument.</summary>
        public int Value { get; } = value;
    }

    /// <summary>Provides the construction type through WPF's custom-type contract.</summary>
    private sealed class CustomItem : ICustomTypeProvider
    {
        /// <inheritdoc/>
        public Type GetCustomType() => typeof(Constructible);
    }

    /// <summary>Would redirect TypeDescriptor reflection if it were consulted.</summary>
    private sealed class RedirectProvider : TypeDescriptionProvider
    {
        /// <summary>Gets the number of reflection-type requests.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        public override Type GetReflectionType(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type objectType,
            object? instance)
        {
            Calls++;
            return typeof(NoDefault);
        }
    }
}
