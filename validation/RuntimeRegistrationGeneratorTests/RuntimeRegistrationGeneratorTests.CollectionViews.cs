// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Validation;

/// <summary>Checks automatic collection-view source and item registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The emitted source registration call prefix.</summary>
    private const string CollectionRegistrationPrefix = "CollectionViewTypeRegistry.RegisterCollectionType(typeof(";

    /// <summary>The minimal collection-view and registry contracts.</summary>
    private const string CollectionViewContracts = """
        namespace System.Windows.Data
        {
            public class ListCollectionView { public ListCollectionView(System.Collections.IList list) { } }
            public class CollectionViewSource
            {
                public object Source { get; set; } = null!;
                public static object GetDefaultView(object source) => source;
            }
            public class Binding { public object Source { get; set; } = null!; }
        }
        namespace System.Windows
        {
            public class FrameworkElement { public object DataContext { get; set; } = null!; }
            public class FrameworkContentElement { public object DataContext { get; set; } = null!; }
        }
        namespace System.Windows.Controls
        {
            public class ItemsControl { public System.Collections.IEnumerable ItemsSource { get; set; } = null!; }
        }
        namespace System.ComponentModel
        {
            public interface ICollectionView { }
            public interface ICollectionViewFactory { }
        }
        namespace RPF
        {
            public static class CollectionViewTypeRegistry
            {
                public static void RegisterCollectionType(System.Type type) { }
                public static void RegisterItemType(System.Type type) { }
            }
        }
        """;

    /// <summary>Direct inputs register every plausible interface item while retaining runtime selection order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRegistersDirectSourcesAndCandidateItems()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Windows.Data;
            namespace Other { public interface IEnumerable<T> { } }
            public class Item { }
            public class Representative { }
            public class Alternate { }
            public sealed class Multi : ArrayList, Other.IEnumerable<Alternate>, IEnumerable<Item>
            {
                IEnumerator<Item> IEnumerable<Item>.GetEnumerator() => throw null!;
            }
            public class Consumer
            {
                public void Build(IList unknown)
                {
                    _ = new ListCollectionView(list: new List<Item>());
                    ListCollectionView targetTyped = new(new Multi());
                    _ = new ListCollectionView(new ArrayList { new Representative() });
                    _ = new ListCollectionView(new List<int?>());
                    _ = new ListCollectionView(new Item[0]);
                    _ = new ListCollectionView(unknown);
                    _ = new List<Alternate>();
                }
            }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var source in new[]
        {
            "global::System.Collections.Generic.List<global::Item>", "global::Multi", "global::System.Collections.ArrayList",
            "global::System.Collections.Generic.List<int?>", "global::Item[]",
        })
        {
            await Assert.That(result.Source.Contains($"RegisterCollectionType(typeof({source}))", StringComparison.Ordinal)).IsTrue();
        }

        foreach (var item in new[] { "global::Item", "global::Alternate", "global::Representative", "int?" })
        {
            await Assert.That(result.Source.Contains($"RegisterItemType(typeof({item}))", StringComparison.Ordinal)).IsTrue();
        }

        await Assert.That(result.Source.Contains("RegisterCollectionType(typeof(global::System.Collections.Generic.List<global::Alternate>))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Private and open constructed inputs report the need for accessible explicit registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewUnnameableTypesAreDiagnosed()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Windows.Data;
            public class Owner<T>
            {
                private class Hidden { }
                public void Build() { _ = new ListCollectionView(new List<Hidden>()); _ = new ListCollectionView(new List<T>()); }
            }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
            diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("CollectionViewTypeRegistry.Register", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>User-defined conversions do not identify the object stored in a view or collection initializer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewSkipsUserDefinedConversions()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Windows.Data;
            public class Stored { }
            public class Original { public static implicit operator Stored(Original value) => new(); }
            public class Consumer
            {
                public void Build()
                {
                    _ = new ListCollectionView(new List<Stored> { new Original() });
                }
            }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(global::Original))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(global::Stored))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Boxed nullable representatives have their underlying runtime type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRegistersBoxedNullableUnderlyingType()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Windows.Data;
            public class Consumer
            {
                public void Build() => _ = new ListCollectionView(new ArrayList { new int?(5), new int?() });
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(int))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(int?))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A numeric initializer conversion registers the type passed to the collection's Add method.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRegistersNumericInitializerTarget()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Windows.Data;
            public class LongList : ArrayList { public void Add(long value) => base.Add(value); }
            public class Consumer { public void Build() => _ = new ListCollectionView(new LongList { new int() }); }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(long))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(int))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A shadowed global registry does not redirect generated registration calls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRegistryShadowRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class RPF { public static class CollectionViewTypeRegistry
            {
                public static void RegisterCollectionType(System.Type type) { }
                public static void RegisterItemType(System.Type type) { }
            } }
            public class Item { }
            public class Consumer
            {
                public void Build() => _ = new System.Windows.Data.ListCollectionView(new System.Collections.Generic.List<Item>());
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(CollectionRegistrationPrefix, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>Framework default-view APIs register exact direct list inputs, including inherited property uses.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRegistersDirectDefaultViewSources()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Windows.Data;
            using System.Windows.Controls;
            public class First { }
            public class Second { }
            public class Third { }
            public class Fourth { }
            public class Derived : ItemsControl { }
            public class Consumer
            {
                public void Build()
                {
                    _ = CollectionViewSource.GetDefaultView(new List<First>());
                    _ = new CollectionViewSource { Source = new List<Second>() };
                    new Derived().ItemsSource = new List<Third>();
                    _ = CollectionViewSource.GetDefaultView(new Fourth[0]);
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "First", "Second", "Third", "Fourth" })
        {
            await Assert.That(result.Source.Contains($"RegisterItemType(typeof(global::{name}))", StringComparison.Ordinal)).IsTrue();
        }
    }

    /// <summary>Lookalikes and sources that substitute their backing view or list do not generate registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewSkipsDefaultViewSubstitutionsAndLookalikes()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.ComponentModel;
            using System.Windows.Data;
            using System.Windows.Controls;
            public class HiddenItem { }
            public class OtherItem { }
            public class Indirect : ArrayList, IListSource
            {
                public bool ContainsListCollection => false;
                public IList GetList() => new ArrayList();
            }
            public class Hidden : ItemsControl { public new IEnumerable ItemsSource { get; set; } = null!; }
            public class Factory : ArrayList, ICollectionViewFactory { }
            public class ExistingView : ArrayList, ICollectionView { }
            public class Other { public static object GetDefaultView(object value) => value; }
            public class Consumer
            {
                public void Build()
                {
                    _ = CollectionViewSource.GetDefaultView(new Indirect());
                    _ = new CollectionViewSource { Source = new Indirect() };
                    _ = CollectionViewSource.GetDefaultView(new Factory());
                    _ = CollectionViewSource.GetDefaultView(new ExistingView());
                    new Hidden().ItemsSource = new List<HiddenItem>();
                    _ = Other.GetDefaultView(new List<OtherItem>());
                    _ = CollectionViewSource.GetDefaultView(new HashSet<OtherItem>());
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(CollectionRegistrationPrefix, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("CollectionViewTypeRegistry.RegisterItemType(typeof(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Binding sources and both framework data-context properties register direct list inputs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRegistersDirectBindingSources()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Windows;
            using System.Windows.Data;
            public class First { }
            public class Second { }
            public class Third { }
            public class Derived : FrameworkElement { }
            public class Content : FrameworkContentElement { }
            public class Consumer
            {
                public void Build()
                {
                    _ = new Binding { Source = new List<First>() };
                    new Derived().DataContext = new List<Second>();
                    _ = new Content { DataContext = new List<Third>() };
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "First", "Second", "Third" })
        {
            await Assert.That(result.Source.Contains($"RegisterItemType(typeof(global::{name}))", StringComparison.Ordinal)).IsTrue();
            await Assert.That(result.Source.Contains($"RegisterCollectionType(typeof(global::System.Collections.Generic.List<global::{name}>))", StringComparison.Ordinal)).IsTrue();
        }
    }

    /// <summary>Hidden lookalikes and substituted binding collections are not treated as exact default lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewSkipsBindingLookalikesAndSubstitutions()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.ComponentModel;
            using System.Windows;
            using System.Windows.Data;
            public class Item { }
            public class Hidden : FrameworkElement { public new object DataContext { get; set; } = null!; }
            public class Other { public object Source { get; set; } = null!; }
            public class Indirect : ArrayList, IListSource
            {
                public bool ContainsListCollection => false;
                public IList GetList() => new ArrayList();
            }
            public class Consumer
            {
                public void Build()
                {
                    _ = new Binding { Source = new Indirect() };
                    _ = new FrameworkContentElement { DataContext = new Indirect() };
                    _ = new Hidden { DataContext = new List<Item>() };
                    _ = new Other { Source = new List<Item>() };
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(CollectionRegistrationPrefix, StringComparison.Ordinal)).IsFalse();
    }
}
