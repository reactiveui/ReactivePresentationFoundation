// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using BenchmarkDotNet.Attributes;

namespace RPF.FallbackGuard.Benchmarks;

/// <summary>Measures the reflection fallback gates of the XAML schema, the value serializer and the collection view registries.</summary>
public class FallbackGuardBenchmarks
{
    /// <summary>The markup that <see cref="ParseGraph"/> parses.</summary>
    private const string SampleMarkup =
        "<SampleHolder xmlns=\"clr-namespace:RPF.FallbackGuard.Benchmarks;assembly=RPF.FallbackGuard.Benchmarks\" Title=\"x\">" +
        "<SampleItem Name=\"a\" Count=\"1\"/><SampleItem Name=\"b\" Count=\"2\"/><SampleItem Name=\"c\" Count=\"3\"/>" +
        "</SampleHolder>";

    /// <summary>Reads the gate of every registry once, the way a lookup does before it chooses reflection or a registration.</summary>
    /// <returns>The number of gates that are open.</returns>
    [Benchmark]
    public int RegistryGates() =>
        Open(XamlSchemaMemberRegistry.ReflectionFallbackEnabled) +
        Open(XamlCollectionSchemaRegistry.ReflectionFallbackEnabled) +
        Open(XamlCollectionMethodRegistry.ReflectionFallbackEnabled) +
        Open(XamlDependencyPropertyFieldRegistry.ReflectionFallbackEnabled) +
        Open(XamlDictionaryEntryRegistry.ReflectionFallbackEnabled) +
        Open(XamlPrivateAccessTypeRegistry.ReflectionFallbackEnabled) +
        Open(XamlShouldSerializeRegistry.ReflectionFallbackEnabled) +
        Open(XamlAttributeTypeNameRegistry.ReflectionFallbackEnabled) +
        Open(XamlValueSerializerRegistry.ReflectionFallbackEnabled) +
        Open(CollectionViewTypeRegistry.ReflectionFallbackEnabled);

    /// <summary>Builds a schema and reads every member of a type and a collection, which asks the registries for reflection each time.</summary>
    /// <returns>The number of members read.</returns>
    [Benchmark]
    public int SchemaMembers()
    {
        var context = new XamlSchemaContext();
        var count = 0;
        var type = context.GetXamlType(typeof(SampleItem));
        foreach (var member in type.GetAllMembers())
        {
            count += Open(member.Type is not null);
            count += Open(member.IsReadOnly);
        }

        var collection = context.GetXamlType(typeof(List<SampleItem>));
        count += Open(collection.IsCollection);
        count += Open(collection.ItemType is not null);
        count += collection.GetAllMembers().Count;
        return count;
    }

    /// <summary>Parses a small object graph with a collection, which exercises the reader and writer lookups end to end.</summary>
    /// <returns>The parsed root.</returns>
    [Benchmark]
    public object? ParseGraph() => XamlServices.Parse(SampleMarkup);

    /// <summary>Counts a gate.</summary>
    /// <param name="value">The gate.</param>
    /// <returns>One when the gate is open, otherwise zero.</returns>
    private static int Open(bool value) => value ? 1 : 0;
}
