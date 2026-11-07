// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks collection registrations discovered through stable local variables.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Stable locals and aliases preserve exact source and candidate item types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewFindsStableLocalAndAlias()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Windows.Data;
            public class Item { }
            public class Consumer
            {
                private static void Read(IList value) { _ = value.Count; }
                public void Build()
                {
                    IList source = new List<Item>();
                    IList alias = (source);
                    Read(source);
                    _ = source.Count;
                    _ = new ListCollectionView((alias));
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterCollectionType(typeof(global::System.Collections.Generic.List<global::Item>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(global::Item))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Local discovery applies to each supported view, binding and source-property entry point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewFindsStableLocalsAcrossEntryPoints()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Windows;
            using System.Windows.Controls;
            using System.Windows.Data;
            public class A { } public class B { } public class C { } public class D { } public class E { } public class F { }
            public class Consumer
            {
                public void Build()
                {
                    var a = new List<A>(); _ = CollectionViewSource.GetDefaultView(a);
                    var b = new List<B>(); _ = new CollectionViewSource { Source = b };
                    var c = new List<C>(); _ = new ItemsControl { ItemsSource = c };
                    var d = new List<D>(); _ = new Binding { Source = d };
                    var e = new List<E>(); _ = new FrameworkElement { DataContext = e };
                    var f = new List<F>(); _ = new FrameworkContentElement { DataContext = f };
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "A", "B", "C", "D", "E", "F" })
        {
            await Assert.That(result.Source.Contains($"RegisterItemType(typeof(global::{name}))", StringComparison.Ordinal)).IsTrue();
            await Assert.That(result.Source.Contains($"RegisterCollectionType(typeof(global::System.Collections.Generic.List<global::{name}>))", StringComparison.Ordinal)).IsTrue();
        }
    }

    /// <summary>Writes, captures and by-reference uses invalidate the exact-local proof.</summary>
    /// <param name="extra">The code using or replacing the local.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("source = new List<Item>();")]
    [Arguments("_ = new ListCollectionView(source); source = new List<Item>();")]
    [Arguments("while (System.DateTime.Now.Ticks == 0) { _ = new ListCollectionView(source); source = new List<Item>(); }")]
    [Arguments("System.Action replace = () => source = new List<Item>(); replace();")]
    [Arguments("Replace(ref source);")]
    [Arguments("Inspect(in source);")]
    [Arguments("Inspect(source);")]
    [Arguments("Inspect(value: source);")]
    [Arguments("dynamic receiver = new Inspector(); receiver.Inspect(source);")]
    [Arguments("ref IList alias = ref source; _ = alias.Count;")]
    public async Task CollectionViewRejectsMutableOrEscapedLocals(string extra)
    {
        var result = Generate(
            $$"""
            using System.Collections;
            using System.Collections.Generic;
            using System.Windows.Data;
            public class Item { }
            public class Inspector { public void Inspect(in IList value) { } }
            public class Consumer
            {
                private static void Replace(ref IList value) => value = new List<Item>();
                private static void Inspect(in IList value) { _ = value.Count; }
                public void Build()
                {
                    IList source = new List<Item>();
                    {{extra}}
                    _ = new ListCollectionView(source);
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(CollectionRegistrationPrefix, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A conversion that replaces the initial object is not followed through a local.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRejectsUserConvertedLocal()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Windows.Data;
            public class Item { }
            public class Wrapper : ArrayList
            {
                public static implicit operator Wrapper(Item item) => new();
            }
            public class Consumer
            {
                public void Build()
                {
                    Wrapper source = new Item();
                    _ = new ListCollectionView(source);
                }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(CollectionRegistrationPrefix, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Boxing a nullable collection stores its underlying value type as the runtime source.</summary>
    /// <param name="source">The source expression or local sequence.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("_ = new ListCollectionView(new ValueList?(new ValueList()));")]
    [Arguments("ValueList? value = new ValueList?(new ValueList()); IList source = value; _ = new ListCollectionView(source);")]
    [Arguments("ValueList? value = new ValueList?(new ValueList()); _ = new ListCollectionView(value);")]
    public async Task CollectionViewRegistersBoxedNullableSource(string source)
    {
        var result = Generate(
            $$"""
            using System;
            using System.Collections;
            using System.Windows.Data;
            public struct ValueList : IList
            {
                public bool IsFixedSize => false;
                public bool IsReadOnly => false;
                public int Count => 0;
                public bool IsSynchronized => false;
                public object SyncRoot => this;
                public object this[int index] { get => null!; set { } }
                public int Add(object value) => 0;
                public void Clear() { }
                public bool Contains(object value) => false;
                public int IndexOf(object value) => -1;
                public void Insert(int index, object value) { }
                public void Remove(object value) { }
                public void RemoveAt(int index) { }
                public void CopyTo(Array array, int index) { }
                public IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
            }
            public class Consumer { public void Build() { {{source}} } }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterCollectionType(typeof(global::ValueList))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterCollectionType(typeof(global::ValueList?))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>An implicit by-reference extension receiver can expose local storage to the callee.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewRejectsByReferenceExtensionReceiver()
    {
        var result = Generate(
            """
            using System;
            using System.Collections;
            using System.Windows.Data;
            public struct ValueList : IList
            {
                public bool IsFixedSize => false;
                public bool IsReadOnly => false;
                public int Count => 0;
                public bool IsSynchronized => false;
                public object SyncRoot => this;
                public object this[int index] { get => null!; set { } }
                public int Add(object value) => 0;
                public void Clear() { }
                public bool Contains(object value) => false;
                public int IndexOf(object value) => -1;
                public void Insert(int index, object value) { }
                public void Remove(object value) { }
                public void RemoveAt(int index) { }
                public void CopyTo(Array array, int index) { }
                public IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
            }
            public static class Extensions { public static void Inspect(this in ValueList value) { } }
            public class Consumer
            {
                public void Build() { var source = new ValueList(); source.Inspect(); _ = new ListCollectionView(source); }
            }
            """,
            contractSource: CollectionViewContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(CollectionRegistrationPrefix, StringComparison.Ordinal)).IsFalse();
    }
}
