// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks the writer's null-default lookup against AttributeCollection semantics.</summary>
[NotInParallel]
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

    /// <summary>Array collection tags follow CLR array assignability, including value-type and nested arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionMatchesArrayPropertyUsingClrAssignability()
    {
        const int ArrayCaseCount = 6;
        var properties = MarkupWriter.GetMarkupObjectFor(new ArrayDefaults()).Properties;
        var method = typeof(MarkupWriter).GetMethod("IsMatchingArray", BindingFlags.Static | BindingFlags.NonPublic)!;
        var tagMethod = typeof(MarkupWriter).GetMethod("NeedToWriteExplicitTag", BindingFlags.Static | BindingFlags.NonPublic)!;
        var checkedCount = 0;
        foreach (var property in properties)
        {
            (Type elementType, bool expected)[] cases = property.Name switch
            {
                nameof(ArrayDefaults.Objects) => [(typeof(string), true), (typeof(int), false)],
                nameof(ArrayDefaults.Integers) => [(typeof(uint), true), (typeof(long), false)],
                nameof(ArrayDefaults.Nested) => [(typeof(string[]), true), (typeof(int[]), false)],
                _ => [],
            };

            foreach (var (elementType, expected) in cases)
            {
                var extension = new ArrayExtension(elementType);
                var actual = (bool)method.Invoke(null, [property, extension])!;
                await Assert.That(actual).IsEqualTo(expected);
                var needsTag = (bool)tagMethod.Invoke(null, [property, MarkupWriter.GetMarkupObjectFor(extension)])!;
                await Assert.That(needsTag).IsEqualTo(!expected);
                checkedCount++;
            }
        }

        await Assert.That(checkedCount).IsEqualTo(ArrayCaseCount);
    }

    /// <summary>The same writer decisions work with registered array types and dynamic fallback disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredArrayExtensionMatchesArrayProperty()
    {
        const string SwitchName = "RPF.XamlArrayDynamicCodeFallbackEnabled";
        var previous = !AppContext.TryGetSwitch(SwitchName, out var enabled) || enabled;
        RPF.XamlArrayRegistration<string>.Register();
        RPF.XamlArrayRegistration<int>.Register();
        RPF.XamlArrayRegistration<uint>.Register();
        RPF.XamlArrayRegistration<long>.Register();
        RPF.XamlArrayRegistration<string[]>.Register();
        RPF.XamlArrayRegistration<int[]>.Register();
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, false);
            await ArrayExtensionMatchesArrayPropertyUsingClrAssignability();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>A missing extension type retains the original null failure in both discovery modes.</summary>
    /// <param name="dynamicFallback">Whether dynamic array-type creation is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ArrayExtensionWithoutTypeRetainsNullFailure(bool dynamicFallback)
    {
        const string SwitchName = "RPF.XamlArrayDynamicCodeFallbackEnabled";
        var previous = !AppContext.TryGetSwitch(SwitchName, out var enabled) || enabled;
        MarkupProperty? property = null;
        foreach (var item in MarkupWriter.GetMarkupObjectFor(new ArrayDefaults()).Properties)
        {
            if (item.Name == nameof(ArrayDefaults.Objects))
            {
                property = item;
                break;
            }
        }

        ArgumentNullException.ThrowIfNull(property);
        var method = typeof(MarkupWriter).GetMethod("IsMatchingArray", BindingFlags.Static | BindingFlags.NonPublic)!;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, dynamicFallback);
            var exception = await Assert.That(() => method.Invoke(null, [property, new ArrayExtension()])).ThrowsExactly<TargetInvocationException>();
            await Assert.That(exception!.InnerException).IsTypeOf<NullReferenceException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>Supplies arrays for checking collection-tag decisions.</summary>
    public sealed class ArrayDefaults
    {
        /// <summary>Gets or sets a reference-type array.</summary>
        [DefaultValue(null)]
        public object[] Objects { get; set; } = ["item"];

        /// <summary>Gets or sets a value-type array.</summary>
        [DefaultValue(null)]
        public int[] Integers { get; set; } = [1];

        /// <summary>Gets or sets an array of reference-type arrays.</summary>
        [DefaultValue(null)]
        public object[][] Nested { get; set; } = [["item"]];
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
