// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Validation;

/// <summary>Checks automatic collection-view source and item registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The minimal collection-view and registry contracts.</summary>
    private const string CollectionViewContracts = """
        namespace System.Windows.Data
        {
            public class ListCollectionView { public ListCollectionView(System.Collections.IList list) { } }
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
        await Assert.That(result.Source.Contains("CollectionViewTypeRegistry.RegisterCollectionType(typeof(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }
}
