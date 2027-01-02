// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace RPF.Validation;

/// <summary>Checks indexed CLR access against the real registered reflection and conversion paths.</summary>
public sealed class BindingIndexerResolverTests
{
    /// <summary>The replacement written through the resolved accessor.</summary>
    private const string UpdatedValue = "updated";

    /// <summary>Does not attempt DLR call-site generation on a runtime without dynamic code.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DynamicFallbackIsUnavailableWithoutDynamicCode()
    {
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            return;
        }

        var type = typeof(System.Dynamic.ExpandoObject);
        RuntimeTypeRegistry.RegisterPropertyLookup(type);
        var accessor = BindingIndexerResolver.Resolve(type, null, [new(typeof(int), 1)]);
        await Assert.That(accessor).IsNull();
    }

    /// <summary>Finds an inherited renamed default indexer and invokes its getter and setter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InheritedDefaultIndexerUsesRegisteredAccessor()
    {
        const double Column = 2.5;
        const string ColumnText = "2.5";
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedIndexer));
        var owner = new DerivedIndexer();
        var accessor = BindingIndexerResolver.Resolve(typeof(DerivedIndexer), null, [new(null, "1"), new(null, ColumnText)]);

        await Assert.That(accessor?.Property?.Name).IsEqualTo("Slot");
        await Assert.That(accessor?.ValueType).IsEqualTo(typeof(string));
        await Assert.That(accessor!.TryGetValue(owner, out var original)).IsTrue();
        await Assert.That(original).IsEqualTo((object)"initial");
        accessor.SetValue(owner, UpdatedValue);
        await Assert.That(accessor.TryGetValue(owner, out var updated)).IsTrue();
        await Assert.That(updated).IsEqualTo((object)UpdatedValue);

        var named = BindingIndexerResolver.Resolve(typeof(DerivedIndexer), "Slot", [new(typeof(int), 1), new(typeof(double), Column)]);
        await Assert.That(named?.Property).IsEqualTo(accessor.Property);
        await Assert.That(BindingIndexerResolver.Resolve(typeof(DerivedIndexer), "slot", [new(null, "1"), new(null, ColumnText)])).IsNull();
        await Assert.That(BindingIndexerResolver.Resolve(typeof(DerivedIndexer), null, [new(typeof(string), "1"), new(null, ColumnText)])).IsNull();
    }

    /// <summary>Preserves the array element type and distinguishes absent list positions from null values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ArraysUseTheListIndexerWithoutRegistration()
    {
        var owner = new string?[1];
        var accessor = BindingIndexerResolver.Resolve(owner.GetType(), null, [new(null, "0")]);

        await Assert.That(accessor?.UsesList).IsTrue();
        await Assert.That(accessor?.ValueType).IsEqualTo(typeof(string));
        await Assert.That(accessor!.TryGetValue(owner, out var original)).IsTrue();
        await Assert.That(original).IsNull();
        accessor.SetValue(owner, UpdatedValue);
        await Assert.That(owner[0]).IsEqualTo(UpdatedValue);

        var missing = BindingIndexerResolver.Resolve(owner.GetType(), null, [new(null, "1")]);
        await Assert.That(missing!.TryGetValue(owner, out _)).IsFalse();
    }

    /// <summary>Preserves the actual integer indexer when its meaning differs from IList.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PublicCustomIndexerPrecedesListFallback()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(KeyedValues));
        var owner = new KeyedValues { "4" };
        var accessor = BindingIndexerResolver.Resolve(typeof(KeyedValues), null, [new(null, "4")]);

        await Assert.That(accessor?.UsesList).IsFalse();
        await Assert.That(accessor?.ValueType).IsEqualTo(typeof(string));
        await Assert.That(accessor!.TryGetValue(owner, out var value)).IsTrue();
        await Assert.That(value).IsEqualTo((object)"4");
    }

    /// <summary>Uses assignability for typed keys and keeps trying when a textual key cannot be parsed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverloadedIndexerMatchesTypedAndTextualKeys()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(OverloadedIndexer));
        var owner = new OverloadedIndexer();
        var integer = BindingIndexerResolver.Resolve(typeof(OverloadedIndexer), null, [new(typeof(int), 1)]);
        var typedString = BindingIndexerResolver.Resolve(typeof(OverloadedIndexer), null, [new(typeof(string), "1")]);
        var literal = BindingIndexerResolver.Resolve(typeof(OverloadedIndexer), null, [new(null, "text")]);

        await Assert.That(integer!.TryGetValue(owner, out var integerValue)).IsTrue();
        await Assert.That(integerValue).IsEqualTo((object)1);
        await Assert.That(typedString!.TryGetValue(owner, out var typedStringValue)).IsTrue();
        await Assert.That(typedStringValue).IsEqualTo((object)"1");
        await Assert.That(literal!.TryGetValue(owner, out var literalValue)).IsTrue();
        await Assert.That(literalValue).IsEqualTo((object)"text");
    }

    /// <summary>Converts literal keys with the registered TypeDescriptor converter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredConverterSuppliesIndexKey()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ConvertedIndexer));
        RuntimeTypeRegistration<ConvertedKey>.RegisterConverter();
        var owner = new ConvertedIndexer();
        var accessor = BindingIndexerResolver.Resolve(typeof(ConvertedIndexer), null, [new(null, "token")]);

        await Assert.That(accessor!.TryGetValue(owner, out var value)).IsTrue();
        await Assert.That(value).IsEqualTo((object)"converted:token");
    }

    /// <summary>Preserves actionable diagnostics when an owner or key converter needs registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredLookupReportsMissingMetadata()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return;
        }

        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(UnregisteredKeyIndexer));
        var missingOwner = await Assert.That(static () => BindingIndexerResolver.Resolve(typeof(PropertyPathIndexedAccessorTests.UnregisteredIndexer), null, [new(null, "1")]))
            .Throws<RuntimeTypeRegistrationException>();
        await Assert.That(missingOwner!.Message).Contains("RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))");
        var missingConverter = await Assert.That(static () => BindingIndexerResolver.Resolve(typeof(UnregisteredKeyIndexer), null, [new(null, "token")]))
            .Throws<RuntimeTypeRegistrationException>();
        await Assert.That(missingConverter!.Message).Contains("RuntimeTypeRegistration<T>.RegisterConverter()");
    }

    /// <summary>Provides a custom-named, multi-argument CLR indexer.</summary>
    public class NamedIndexer
    {
        /// <summary>Holds values written through the indexer.</summary>
        private readonly Dictionary<(int Row, double Column), string> _values = [];

        /// <summary>Gets or sets the value at the requested coordinate.</summary>
        /// <param name="row">The indexed row.</param>
        /// <param name="column">The indexed column.</param>
        /// <returns>The current value.</returns>
        [IndexerName("Slot")]
        public string this[int row, double column]
        {
            get => _values.TryGetValue((row, column), out var value) ? value : "initial";
            set => _values[(row, column)] = value;
        }
    }

    /// <summary>Inherits both the default member name and the property.</summary>
    public sealed class DerivedIndexer : NamedIndexer;

    /// <summary>Indexes elements by their integer key as well as by the explicit IList position.</summary>
    public sealed class KeyedValues : KeyedCollection<int, string>
    {
        /// <inheritdoc/>
        protected override int GetKeyForItem(string item) => int.Parse(item, CultureInfo.InvariantCulture);
    }

    /// <summary>Distinguishes integer and textual keys with the same representation.</summary>
    public sealed class OverloadedIndexer
    {
        /// <summary>Returns the integer key.</summary>
        /// <param name="key">The integer key.</param>
        /// <returns>The key.</returns>
        public int this[int key] => key;

        /// <summary>Returns the textual key.</summary>
        /// <param name="key">The textual key.</param>
        /// <returns>The key.</returns>
        public string this[string key] => key;
    }

    /// <summary>Receives keys produced by the fixture's registered converter.</summary>
    public sealed class ConvertedIndexer
    {
        /// <summary>Gets the represented text.</summary>
        /// <param name="value">The converted key.</param>
        /// <returns>The text in the key.</returns>
        [SuppressMessage("Design", "CA1043", Justification = "WPF binding indexers accept custom key types and resolve textual keys through their converters.")]
        public string this[ConvertedKey value] => value.Text;
    }

    /// <summary>Parses a textual key into its typed representation.</summary>
    public sealed class KeyConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new ConvertedKey($"converted:{(string)value}");
    }

    /// <summary>Receives keys whose converter registration is intentionally omitted.</summary>
    public sealed class UnregisteredKeyIndexer
    {
        /// <summary>Gets the represented text.</summary>
        /// <param name="value">The converted key.</param>
        /// <returns>The text in the key.</returns>
        [SuppressMessage("Design", "CA1043", Justification = "WPF binding indexers accept custom key types, which need converter registration for textual keys in Native AOT.")]
        public string this[UnregisteredKey value] => value.Text;
    }

    /// <summary>Provides a key with its own fixture converter.</summary>
    /// <param name="Text">The text in the key.</param>
    [TypeConverter(typeof(KeyConverter))]
    public sealed record ConvertedKey(string Text);

    /// <summary>Provides a key without a converter registration.</summary>
    /// <param name="Text">The text in the key.</param>
    public sealed record UnregisteredKey(string Text);
}
