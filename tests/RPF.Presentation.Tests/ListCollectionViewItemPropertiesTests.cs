// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native source metadata independently of filtering and item getter execution.</summary>
public sealed class ListCollectionViewItemPropertiesTests
{
    /// <summary>Typed empty sources expose descriptors through the canonical implicit interface getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedSourcesExposeFreshMetadataWithoutReadingItemValues()
    {
        var view = new ListCollectionView(new List<MetadataItem>());
        var first = view.ItemProperties;
        var second = ((IItemProperties)view).ItemProperties;
        await Assert.That(first.Count).IsEqualTo(1);
        await Assert.That(first[0].Name).IsEqualTo(nameof(MetadataItem.Value));
        await Assert.That(first[0].PropertyType).IsEqualTo(typeof(string));
        await Assert.That(first[0].Descriptor is PropertyDescriptor).IsTrue();
        await Assert.That(ReferenceEquals(first, second) || ReferenceEquals(first[0], second[0])).IsFalse();
        await Assert.That(first[0].Descriptor).IsSameReferenceAs(second[0].Descriptor);
        var getter = typeof(ListCollectionView).GetProperty(nameof(ListCollectionView.ItemProperties))!.GetMethod!;
        await Assert.That(getter.IsPublic && getter.IsVirtual && getter.IsFinal).IsTrue();
        await Assert.That(typeof(IItemProperties).IsAssignableFrom(typeof(CollectionView))).IsFalse();
    }

    /// <summary>Untyped sources sample their first non-null item again after source changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UntypedMetadataTracksSourceShapeAndForwardsThroughOwner()
    {
        var source = new ObservableCollection<object?>();
        var view = new ListCollectionView(source);
        await Assert.That(view.ItemProperties is null).IsTrue();
        source.Add(null);
        await Assert.That(view.ItemProperties is null).IsTrue();
        source.Add(new MetadataItem());
        var owner = new ItemsControl { ItemsSource = view };
        await Assert.That(((IItemProperties)owner.Items).ItemProperties![0].Name).IsEqualTo(nameof(MetadataItem.Value));
        source.Clear();
        source.Add("text");
        await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(string.Length));
        source.Clear();
        source.Add(1);
        await Assert.That(view.ItemProperties.Count).IsEqualTo(0);
        owner.ItemsSource = null;
        await Assert.That(((IItemProperties)owner.Items).ItemProperties is null).IsTrue();
    }

    /// <summary>Custom instance and list descriptors take precedence over ordinary reflected members.</summary>
    /// <param name="typed">Whether list metadata is supplied without any source items.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomAndTypedListsSupplyTheirOwnDescriptors(bool typed)
    {
        var view = new ListCollectionView(typed ? new MetadataList() : new ArrayList { new CustomMetadata() });
        await Assert.That(view.ItemProperties.Count).IsEqualTo(1);
        await Assert.That(view.ItemProperties[0].Name).IsEqualTo(nameof(CustomMetadata));
        await Assert.That(view.ItemProperties[0].PropertyType).IsEqualTo(typeof(decimal));
    }

    /// <summary>An untyped source needs a representative projected item while a typed source retains its declared shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FilteredEmptyUntypedViewsHaveNoRepresentativeMetadata()
    {
        var untyped = new ListCollectionView(new ArrayList { new MetadataItem() }) { Filter = static _ => false };
        var typed = new ListCollectionView(new List<MetadataItem> { new() }) { Filter = static _ => false };
        await Assert.That(untyped.ItemProperties is null).IsTrue();
        await Assert.That(typed.ItemProperties.Count).IsEqualTo(1);
    }

    /// <summary>Unshaped non-notifying lists expose their current source shape on each metadata read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnnotifyingSourcesReevaluateMetadataOnRead()
    {
        var source = new ArrayList();
        var view = new ListCollectionView(source);
        await Assert.That(view.ItemProperties is null).IsTrue();
        _ = source.Add(new MetadataItem());
        await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(MetadataItem.Value));
        source.Clear();
        _ = source.Add("text");
        await Assert.That(view.ItemProperties[0].Name).IsEqualTo(nameof(string.Length));
    }

    /// <summary>Deferred untyped discovery rejects content access while declared item metadata remains available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferralOnlyBlocksRepresentativeItemDiscovery()
    {
        var untyped = new ListCollectionView(new ArrayList { new MetadataItem() });
        var typed = new ListCollectionView(new List<MetadataItem>());
        using var untypedDefer = untyped.DeferRefresh();
        using var typedDefer = typed.DeferRefresh();
        await Assert.That(() => untyped.ItemProperties).Throws<InvalidOperationException>();
        await Assert.That(typed.ItemProperties.Count).IsEqualTo(1);
    }

    /// <summary>Custom runtime types expose their reflection descriptors rather than their provider's members.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomRuntimeTypesSupplyReflectionMetadata()
    {
        var view = new ListCollectionView(new List<ProvidedMetadata> { new() });
        await Assert.That(view.ItemProperties.Count).IsEqualTo(1);
        await Assert.That(view.ItemProperties[0].Name).IsEqualTo(nameof(MetadataItem.Value));
        await Assert.That(view.ItemProperties[0].Descriptor is PropertyInfo).IsTrue();
    }

    /// <summary>A custom-type contract stops generic inference even when a later contract names a concrete type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomTypeContractTakesPrecedenceOverLaterGenericContract()
    {
        var source = new MixedMetadataList { new ProvidedMetadata() };
        var contracts = source.GetType().GetInterfaces();
        await Assert.That(Array.IndexOf(contracts, typeof(IEnumerable<ProvidedMetadata>)) < Array.IndexOf(contracts, typeof(IEnumerable<OtherMetadata>))).IsTrue();
        var view = new ListCollectionView(source);
        await Assert.That(view.ItemProperties.Count).IsEqualTo(1);
        await Assert.That(view.ItemProperties[0].Name).IsEqualTo(nameof(MetadataItem.Value));
        await Assert.That(view.ItemProperties[0].Descriptor is PropertyInfo).IsTrue();
        using var deferred = view.DeferRefresh();
        await Assert.That(() => view.ItemProperties).Throws<InvalidOperationException>();
    }

    /// <summary>A generic object contract does not hide a later concrete item type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectContractDoesNotHideLaterConcreteContract()
    {
        var source = new MixedObjectList { new OtherMetadata() };
        var contracts = source.GetType().GetInterfaces();
        await Assert.That(Array.IndexOf(contracts, typeof(IEnumerable<object>)) < Array.IndexOf(contracts, typeof(IEnumerable<OtherMetadata>))).IsTrue();
        var view = new ListCollectionView(source);
        await Assert.That(view.ItemProperties.Count).IsEqualTo(1);
        await Assert.That(view.ItemProperties[0].Name).IsEqualTo(nameof(OtherMetadata.Other));
    }

    /// <summary>WPF recognizes interface names without requiring the framework generic interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericInterfaceNameMatchesWpfInference()
    {
        var view = new ListCollectionView(new ForeignContractList());
        await Assert.That(view.ItemProperties.Count).IsEqualTo(1);
        await Assert.That(view.ItemProperties[0].Name).IsEqualTo(nameof(OtherMetadata.Other));
    }

    /// <summary>Contains a deliberately unrelated interface with the WPF-recognized name.</summary>
    private static class ForeignContracts
    {
        /// <summary>Provides a generic interface name without the framework enumeration contract.</summary>
        /// <typeparam name="T">The inferred item type.</typeparam>
        public interface IEnumerable<T>
        {
            /// <summary>Gets a value of the advertised type.</summary>
            T Item { get; }
        }
    }

    /// <summary>Provides a readable descriptor whose value must never be evaluated by metadata discovery.</summary>
    private sealed class MetadataItem
    {
        /// <summary>Gets a value that rejects evaluation.</summary>
        public string Value => throw new InvalidOperationException("Metadata discovery must not execute item getters.");
    }

    /// <summary>Redirects property discovery to a custom runtime type.</summary>
    private sealed class ProvidedMetadata : ICustomTypeProvider
    {
        /// <inheritdoc/>
        public Type GetCustomType() => typeof(MetadataItem);
    }

    /// <summary>A distinct concrete type used to detect incorrect generic inference.</summary>
    private sealed class OtherMetadata
    {
        /// <summary>Gets a marker property.</summary>
        public int Other => 0;
    }

    /// <summary>Lists custom-type items while advertising a second generic contract.</summary>
    private sealed class MixedMetadataList : ArrayList, IEnumerable<ProvidedMetadata>, IEnumerable<OtherMetadata>
    {
        IEnumerator<ProvidedMetadata> IEnumerable<ProvidedMetadata>.GetEnumerator()
        {
            foreach (var item in this)
            {
                yield return (ProvidedMetadata)item!;
            }
        }

        IEnumerator<OtherMetadata> IEnumerable<OtherMetadata>.GetEnumerator()
        {
            foreach (var item in this)
            {
                yield return (OtherMetadata)item!;
            }
        }
    }

    /// <summary>Advertises both an object contract and a more specific contract.</summary>
    private sealed class MixedObjectList : ArrayList, IEnumerable<object>, IEnumerable<OtherMetadata>
    {
        IEnumerator<object> IEnumerable<object>.GetEnumerator()
        {
            foreach (var item in this)
            {
                yield return item!;
            }
        }

        IEnumerator<OtherMetadata> IEnumerable<OtherMetadata>.GetEnumerator()
        {
            foreach (var item in this)
            {
                yield return (OtherMetadata)item!;
            }
        }
    }

    /// <summary>Implements an unrelated interface with the name WPF inspects.</summary>
    private sealed class ForeignContractList : ArrayList, ForeignContracts.IEnumerable<OtherMetadata>
    {
        /// <inheritdoc/>
        public OtherMetadata Item => new();
    }

    /// <summary>Supplies a synthetic property descriptor for an individual source item.</summary>
    private sealed class CustomMetadata : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetProperties() => new([TypeDescriptor.CreateProperty(typeof(CustomMetadata), nameof(CustomMetadata), typeof(decimal))]);
    }

    /// <summary>Supplies item descriptors without requiring a representative source item.</summary>
    private sealed class MetadataList : ArrayList, ITypedList
    {
        /// <inheritdoc/>
        public PropertyDescriptorCollection GetItemProperties(PropertyDescriptor[]? listAccessors) => new CustomMetadata().GetProperties();

        /// <inheritdoc/>
        public string GetListName(PropertyDescriptor[]? listAccessors) => nameof(MetadataList);
    }
}
