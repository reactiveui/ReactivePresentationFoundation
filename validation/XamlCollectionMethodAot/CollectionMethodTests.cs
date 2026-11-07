// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using RPF;

namespace RPF.XamlCollectionMethodAot.Tests;

/// <summary>Checks registered collection method lookup.</summary>
public sealed class CollectionMethodTests
{
    /// <summary>The arity of a dictionary Add method.</summary>
    private const int DictionaryArity = 2;

    /// <summary>Finds only public instance Add methods with the requested arity, including inherited methods.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredMethodsRetainLookupRules()
    {
        XamlCollectionMethodRegistry.Register(typeof(Derived));
        XamlCollectionMethodRegistry.Register(typeof(NoPublicAdd));
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(Derived), 1)).IsTrue();
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(Derived), DictionaryArity)).IsTrue();
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(Derived), 0)).IsFalse();
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(NoPublicAdd), 1)).IsFalse();
    }

    /// <summary>Rejects unregistered types instead of silently reporting no method.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationFailsClearly() =>
        await Assert.That(static () => XamlCollectionMethodRegistry.HasAddMethod(typeof(Unregistered), 1)).Throws<InvalidOperationException>();

    /// <summary>A direct reader root receives generated collection-method registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderRootRegistersDeclaredCollection()
    {
        _ = new System.Xaml.XamlObjectReader(new GeneratedOwner());
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(GeneratedCollection), 1)).IsTrue();
    }

    /// <summary>A base collection with a single-argument Add method.</summary>
    public class Base
    {
        /// <summary>Adds one value.</summary>
        /// <param name="value">The value.</param>
        public void Add(string value) => ArgumentNullException.ThrowIfNull(value);
    }

    /// <summary>A collection with inherited and two-argument Add methods.</summary>
    public sealed class Derived : Base
    {
        /// <summary>Adds a key and value.</summary>
        /// <param name="key">The key.</param>
        /// <param name="value">The value.</param>
        public void Add(string key, string value)
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(value);
        }
    }

    /// <summary>A type without a matching public instance Add method.</summary>
    public sealed class NoPublicAdd
    {
        /// <summary>Gets whether the collection contains a value.</summary>
        public bool HasItems => false;

        /// <summary>Gets the accumulated count.</summary>
        public int Count { get; private set; }

        /// <summary>Adds a value through a static method.</summary>
        /// <param name="value">The value.</param>
        public static void Add(string value) => ArgumentNullException.ThrowIfNull(value);

        /// <summary>Adds a value through a nonpublic instance method.</summary>
        /// <param name="value">The value.</param>
        internal void Add(int value)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            Count += value;
        }
    }

    /// <summary>A type intentionally omitted from registration.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets a placeholder value.</summary>
        public bool Value => true;
    }

    /// <summary>A reader root with a read-only custom collection.</summary>
    public sealed class GeneratedOwner
    {
        /// <summary>Gets the collection.</summary>
        public GeneratedCollection Items { get; } = new();
    }

    /// <summary>A custom collection that does not implement non-generic IList.</summary>
    public sealed class GeneratedCollection : IEnumerable<string>
    {
        /// <summary>The contained items.</summary>
        private readonly List<string> _items = [];

        /// <summary>Adds an item.</summary>
        /// <param name="value">The item.</param>
        public void Add(string value) => _items.Add(value);

        /// <inheritdoc/>
        public IEnumerator<string> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
