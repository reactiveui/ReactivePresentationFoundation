// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Xaml;
using RPF;

namespace RPF.XamlCollectionSchemaIntegration.Tests;

/// <summary>Exercises registered collection discovery through the XAML schema.</summary>
public sealed class CollectionSchemaIntegrationTests
{
    /// <summary>The schema classifies and invokes a registered pattern collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaInvokesRegisteredCollection()
    {
        XamlCollectionSchemaRegistry.Register(typeof(PatternItems));
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(PatternItems));
        var items = new PatternItems();
        await Assert.That(type.IsCollection).IsTrue();
        type.Invoker.AddToCollection(items, "value");
        await Assert.That(items.Values).Contains("value");
    }

    /// <summary>The generated registrations cover an ordinary value and a generic collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaUsesGeneratedRegistrations()
    {
        _ = new XamlObjectReader(new GeneratedOwner());
        var schema = new XamlSchemaContext();
        await Assert.That(schema.GetXamlType(typeof(GeneratedValue)).IsCollection).IsFalse();
        var type = schema.GetXamlType(typeof(List<GeneratedValue>));
        await Assert.That(type.IsCollection).IsTrue();
        await Assert.That(type.Invoker.GetAddMethod(schema.GetXamlType(typeof(GeneratedValue)))).IsNotNull();
    }

    /// <summary>A generated reader root.</summary>
    public sealed class GeneratedOwner
    {
        /// <summary>Gets the generated item.</summary>
        public GeneratedValue Value { get; } = new();

        /// <summary>Gets generated collection metadata.</summary>
        public List<GeneratedValue> Items { get; } = [];
    }

    /// <summary>A plain generated schema type.</summary>
    public sealed class GeneratedValue
    {
        /// <summary>Gets a placeholder.</summary>
        public bool Value => true;
    }

    /// <summary>A collection using the Add and GetEnumerator pattern.</summary>
    public sealed class PatternItems
    {
        /// <summary>Gets the stored values.</summary>
        public List<string> Values { get; } = [];

        /// <summary>Adds an item.</summary>
        /// <param name="item">The item.</param>
        public void Add(string item) => Values.Add(item);

        /// <summary>Gets an enumerator.</summary>
        /// <returns>An enumerator.</returns>
        public IEnumerator GetEnumerator() => Values.GetEnumerator();
    }
}
