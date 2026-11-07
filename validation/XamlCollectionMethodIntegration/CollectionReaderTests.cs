// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Xaml;
using RPF;

namespace RPF.XamlCollectionMethodIntegration.Tests;

/// <summary>Exercises registered collection lookup through the real object reader.</summary>
public sealed class CollectionReaderTests
{
    /// <summary>A read-only custom collection can expose its items when its declared type is registered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredCustomCollectionIsObserved()
    {
        XamlCollectionMethodRegistry.Register(typeof(CustomCollection));
        using var reader = new XamlObjectReader(new Owner { Items = { "registered-item" } });
        var found = false;
        while (reader.Read())
        {
            found |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "registered-item");
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>An unregistered collection fails at the actual reader lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredCollectionFailsAtReader() =>
        await Assert.That(static () => new XamlObjectReader(new UnregisteredOwner { Items = { "item" } })).Throws<InvalidOperationException>();

    /// <summary>A root exposing read-only collection content.</summary>
    public sealed class Owner
    {
        /// <summary>Gets the collection to serialize.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public CustomCollection Items { get; } = new();
    }

    /// <summary>A collection that exposes Add without implementing non-generic IList.</summary>
    public sealed class CustomCollection : IEnumerable<string>
    {
        /// <summary>The stored items.</summary>
        private readonly List<string> _items = [];

        /// <summary>Adds an item.</summary>
        /// <param name="value">The value to add.</param>
        public void Add(string value) => _items.Add(value);

        /// <inheritdoc/>
        public IEnumerator<string> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>A root whose collection is deliberately not registered.</summary>
    public sealed class UnregisteredOwner
    {
        /// <summary>Gets the unregistered collection.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public UnregisteredCollection Items { get; } = new();
    }

    /// <summary>An unregistered collection with an Add method.</summary>
    public sealed class UnregisteredCollection : IEnumerable<string>
    {
        /// <summary>The stored items.</summary>
        private readonly List<string> _items = [];

        /// <summary>Adds an item.</summary>
        /// <param name="value">The value to add.</param>
        public void Add(string value) => _items.Add(value);

        /// <inheritdoc/>
        public IEnumerator<string> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
