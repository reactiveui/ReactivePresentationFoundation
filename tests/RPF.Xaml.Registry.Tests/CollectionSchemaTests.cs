// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Xaml;
using System.Xaml.Schema;
using RPF;

namespace RPF.XamlCollectionSchemaAot.Tests;

/// <summary>Checks registered-only collection schema discovery.</summary>
public sealed class CollectionSchemaTests
{
    /// <summary>Discovers a pattern collection and its add method.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PatternItemsMethodsArePreserved()
    {
        XamlCollectionSchemaRegistry.Register(typeof(PatternItems));
        await Assert.That(XamlTypeCollectionReflector.GetKind(typeof(PatternItems))).IsEqualTo(XamlCollectionKind.Collection);
        await Assert.That(XamlTypeCollectionReflector.GetEnumeratorMethod(typeof(PatternItems))).IsNotNull();
        await Assert.That(XamlTypeCollectionReflector.FindAddMethod(typeof(PatternItems), typeof(string))).IsNotNull();
    }

    /// <summary>Resolves the closed interface's Add method.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GenericInterfaceMethodIsPreserved()
    {
        XamlCollectionSchemaRegistry.Register(typeof(List<string>));
        XamlCollectionSchemaRegistry.Register(typeof(ICollection<string>));
        var kind = XamlTypeCollectionReflector.GetKind(typeof(List<string>));
        var add = XamlTypeCollectionReflector.GetAddMethod(typeof(List<string>), kind);
        var list = new List<string>();
        _ = add.Invoke(list, ["value"]);
        await Assert.That(kind).IsEqualTo(XamlCollectionKind.Collection);
        await Assert.That(list).Contains("value");
    }

    /// <summary>Unregistered metadata fails explicitly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationFails() =>
        await Assert.That(static () => XamlTypeCollectionReflector.GetKind(typeof(Unregistered))).Throws<InvalidOperationException>();

    /// <summary>Arrays require no registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArraysNeedNoRegistration() =>
        await Assert.That(XamlTypeCollectionReflector.GetKind(typeof(string[]))).IsEqualTo(XamlCollectionKind.Array);

    /// <summary>Preserves assembly-visible methods on a non-visible type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InternalPatternMethodsArePreserved()
    {
        var items = new InternalItems();
        items.Add("internal item");
        _ = items.GetEnumerator();
        XamlCollectionSchemaRegistry.Register(typeof(InternalItems));
        await Assert.That(XamlTypeCollectionReflector.GetKind(typeof(InternalItems))).IsEqualTo(XamlCollectionKind.Collection);
        await Assert.That(XamlTypeCollectionReflector.FindAddMethod(typeof(InternalItems), typeof(string))).IsNotNull();
    }

    /// <summary>Closed generic interfaces must be registered separately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingClosedInterfaceRegistrationFails()
    {
        XamlCollectionSchemaRegistry.Register(typeof(List<Unregistered>));
        await Assert.That(static () => XamlTypeCollectionReflector.GetAddMethod(typeof(List<Unregistered>), XamlCollectionKind.Collection)).Throws<InvalidOperationException>();
    }

    /// <summary>Reader roots generate registrations for ordinary types and closed collection contracts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderRootGeneratesSchemaRegistrations()
    {
        _ = new XamlObjectReader(new GeneratedOwner());
        await Assert.That(XamlTypeCollectionReflector.GetKind(typeof(GeneratedOwner))).IsEqualTo(XamlCollectionKind.None);
        await Assert.That(XamlTypeCollectionReflector.GetKind(typeof(GeneratedValue))).IsEqualTo(XamlCollectionKind.None);
        var kind = XamlTypeCollectionReflector.GetKind(typeof(List<GeneratedValue>));
        await Assert.That(kind).IsEqualTo(XamlCollectionKind.Collection);
        await Assert.That(XamlTypeCollectionReflector.GetAddMethod(typeof(List<GeneratedValue>), kind)).IsNotNull();
    }

    /// <summary>A statically constructed reader root.</summary>
    public sealed class GeneratedOwner
    {
        /// <summary>Gets an ordinary schema value.</summary>
        public GeneratedValue Value { get; } = new();

        /// <summary>Gets a closed generic collection.</summary>
        public List<GeneratedValue> Items { get; } = [];
    }

    /// <summary>A non-collection schema value.</summary>
    public sealed class GeneratedValue
    {
        /// <summary>Gets a placeholder.</summary>
        public bool Value => true;
    }

    /// <summary>A pattern-based collection.</summary>
    public sealed class PatternItems
    {
        /// <summary>Adds an item.</summary>
        /// <param name="item">The item.</param>
        public void Add(string item) => ArgumentNullException.ThrowIfNull(item);

        /// <summary>Gets an enumerator.</summary>
        /// <returns>An empty enumerator.</returns>
        public IEnumerator GetEnumerator() => Array.Empty<string>().GetEnumerator();
    }

    /// <summary>A type intentionally omitted from registration.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets an enumerator.</summary>
        /// <returns>An empty enumerator.</returns>
        public IEnumerator GetEnumerator() => Array.Empty<string>().GetEnumerator();
    }

    /// <summary>A non-visible collection with assembly-visible methods.</summary>
    internal sealed class InternalItems
    {
        /// <summary>Stores the collection items.</summary>
        private readonly List<string> _items = [];

        /// <summary>Adds an item.</summary>
        /// <param name="item">The item.</param>
        internal void Add(string item) => _items.Add(item);

        /// <summary>Gets an enumerator.</summary>
        /// <returns>An empty enumerator.</returns>
        internal IEnumerator GetEnumerator() => _items.GetEnumerator();
    }
}
