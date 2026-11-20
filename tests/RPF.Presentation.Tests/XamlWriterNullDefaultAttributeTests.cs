// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks the writer's null-default lookup against AttributeCollection semantics.</summary>
public sealed class XamlWriterNullDefaultAttributeTests
{
    /// <summary>The non-null default used by the test.</summary>
    private const string Other = "other";

    /// <summary>The number of collection properties checked.</summary>
    private const int PropertyCount = 4;

    /// <summary>Normal, derived and provider-supplied attributes retain the framework's Contains behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullDefaultLookupMatchesAttributeCollection()
    {
        var expected = new DefaultValueAttribute(null);
        AttributeCollection[] collections =
        [
            AttributeCollection.Empty,
            new(new DefaultValueAttribute(null)),
            new(new DefaultValueAttribute(Other)),
            new(new DerivedDefaultAttribute(null)),
            new(new DerivedDefaultAttribute(null), new DefaultValueAttribute(Other)),
            new CustomAttributeCollection(new DerivedDefaultAttribute(null)),
            new CustomAttributeCollection(new DefaultValueAttribute(Other)),
            new CustomAttributeCollection(null),
        ];

        var method = typeof(MarkupWriter).GetMethod("HasNullDefaultValue", BindingFlags.Static | BindingFlags.NonPublic)!;
        foreach (var collection in collections)
        {
            var actual = (bool)method.Invoke(null, [collection])!;
            await Assert.That(actual).IsEqualTo(collection.Contains(expected));
        }
    }

    /// <summary>A null default requires a collection tag while an absent or different default does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionTagFollowsDefaultValue()
    {
        var model = new CollectionDefaults();
        var method = typeof(MarkupWriter).GetMethod("NeedToWriteExplicitTag", BindingFlags.Static | BindingFlags.NonPublic)!;
        var item = MarkupWriter.GetMarkupObjectFor("item");
        var checkedCount = 0;
        foreach (var property in MarkupWriter.GetMarkupObjectFor(model).Properties)
        {
            var expected = property.Name switch
            {
                nameof(CollectionDefaults.NullDefault) or nameof(CollectionDefaults.DerivedNullDefault) => true,
                nameof(CollectionDefaults.OtherDefault) or nameof(CollectionDefaults.NoDefault) => false,
                _ => (bool?)null,
            };
            if (expected is null)
            {
                continue;
            }

            var actual = (bool)method.Invoke(null, [property, item])!;
            await Assert.That(actual).IsEqualTo(expected.Value);
            checkedCount++;
        }

        await Assert.That(checkedCount).IsEqualTo(PropertyCount);
    }

    /// <summary>Supplies collection properties with different default metadata.</summary>
    public sealed class CollectionDefaults
    {
        /// <summary>Gets or sets a collection with a null default.</summary>
        [DefaultValue(null)]
        public List<string> NullDefault { get; set; } = ["item"];

        /// <summary>Gets or sets a collection with a derived null-default attribute.</summary>
        [DerivedDefault(null)]
        public List<string> DerivedNullDefault { get; set; } = ["item"];

        /// <summary>Gets or sets a collection with a different default.</summary>
        [DefaultValue(Other)]
        public List<string> OtherDefault { get; set; } = ["item"];

        /// <summary>Gets a collection without default metadata.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<string> NoDefault { get; } = ["item"];
    }

    /// <summary>Represents a derived default-value attribute.</summary>
    /// <param name="value">The supplied default value.</param>
    private sealed class DerivedDefaultAttribute(object? value) : DefaultValueAttribute(value);

    /// <summary>Provides a custom type-indexed attribute response.</summary>
    /// <param name="attribute">The value returned by the type indexer.</param>
    private sealed class CustomAttributeCollection(Attribute? attribute) : AttributeCollection
    {
        /// <inheritdoc/>
        public override Attribute? this[
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type attributeType] => attribute;
    }
}
