// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the canonical mutable and read-only backing dictionary contracts.</summary>
[NotInParallel]
public sealed class LanguageSpecificStringDictionaryTests
{
    /// <summary>The canonical English key.</summary>
    private const string EnglishTag = "en-us";

    /// <summary>The canonical French key.</summary>
    private const string FrenchTag = "fr";

    /// <summary>The English sample name.</summary>
    private const string EnglishName = "Family";

    /// <summary>The French sample name.</summary>
    private const string FrenchName = "Famille";

    /// <summary>The invalid underscore-separated language tag.</summary>
    private const string InvalidTag = "en_us";

    /// <summary>The canonical destination-array parameter name.</summary>
    private const string ArrayParameterName = "array";

    /// <summary>The canonical destination-index parameter name.</summary>
    private const string IndexParameterName = "index";

    /// <summary>The canonical dictionary-value parameter name.</summary>
    private const string ValueParameterName = "value";

    /// <summary>The number of inherited collection interfaces.</summary>
    private const int InterfaceCount = 6;

    /// <summary>The number of directly declared public properties.</summary>
    private const int PropertyCount = 5;

    /// <summary>The number of directly declared public methods including accessors.</summary>
    private const int MethodCount = 16;

    /// <summary>The number of directly declared public methods bearing the CLS attribute.</summary>
    private const int ClsMethodCount = 5;

    /// <summary>The number of directly declared public properties bearing the CLS attribute.</summary>
    private const int ClsPropertyCount = 2;

    /// <summary>The length and lower bound used by shifted-array probes.</summary>
    private const int ShiftedBound = 2;

    /// <summary>The canonical copying parameter sequence.</summary>
    private static readonly string[] CopyParameterNames = [ArrayParameterName, IndexParameterName];

    /// <summary>The canonical lookup parameter sequence.</summary>
    private static readonly string[] LookupParameterNames = ["key", ValueParameterName];

    /// <summary>Frozen source expectations retain the public shape without inventing a constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1100", Justification = "LINQ asserts exact metadata cardinality and parameter ordering in this reflection contract test.")]
    public async Task PublicShapeAndObliviousContracts()
    {
        var type = typeof(LanguageSpecificStringDictionary);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        await Assert.That(type.IsPublic && type.IsSealed).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(InterfaceCount);
        await Assert.That(typeof(IDictionary<XmlLanguage, string>).IsAssignableFrom(type)).IsTrue();
        await Assert.That(typeof(IDictionary).IsAssignableFrom(type)).IsTrue();
        await Assert.That(typeof(IReadOnlyDictionary<XmlLanguage, string>).IsAssignableFrom(type)).IsFalse();
        await Assert.That(type.GetProperties(declared).Length).IsEqualTo(PropertyCount);
        var methods = type.GetMethods(declared);
        await Assert.That(methods.Length).IsEqualTo(MethodCount);
        await Assert.That(methods.Count(static method => method.GetCustomAttribute<CLSCompliantAttribute>() is { IsCompliant: false }))
            .IsEqualTo(ClsMethodCount);
        await Assert.That(type.GetProperties(declared).Count(static property => property.GetCustomAttribute<CLSCompliantAttribute>() is { IsCompliant: false }))
            .IsEqualTo(ClsPropertyCount);
        var constructor = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        await Assert.That(constructor.IsAssembly).IsTrue();
        await Assert.That(constructor.GetParameters().Single().Name).IsEqualTo("innerDictionary");
        await Assert.That(constructor.GetParameters().Single().ParameterType).IsEqualTo(typeof(IDictionary<XmlLanguage, string>));
        var nullability = new NullabilityInfoContext();
        foreach (var property in type.GetProperties(declared))
        {
            await Assert.That(nullability.Create(property).ReadState).IsEqualTo(property.PropertyType.IsValueType ? NullabilityState.NotNull : NullabilityState.Unknown);
        }

        foreach (var method in methods)
        {
            foreach (var parameter in method.GetParameters())
            {
                await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(parameter.ParameterType.IsValueType ? NullabilityState.NotNull : NullabilityState.Unknown);
            }
        }

        var copy = type.GetMethod(nameof(LanguageSpecificStringDictionary.CopyTo))!;
        await Assert.That(copy.GetParameters().Select(static parameter => parameter.Name).SequenceEqual(CopyParameterNames)).IsTrue();
        var lookup = type.GetMethod(nameof(LanguageSpecificStringDictionary.TryGetValue))!;
        await Assert.That(lookup.GetParameters().Select(static parameter => parameter.Name).SequenceEqual(LookupParameterNames)).IsTrue();
    }

    /// <summary>Generic operations retain storage identity, comparisons and backing collection behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1100", Justification = "The LINQ assertion compares the dictionary's ordered enumeration with its backing keys in a contract test.")]
    public async Task GenericMutableDelegationAndLiveViews()
    {
        var backing = new Dictionary<XmlLanguage, string>();
        var dictionary = Create(backing);
        var english = XmlLanguage.GetLanguage(EnglishTag);
        var french = XmlLanguage.GetLanguage(FrenchTag);
        var keys = dictionary.Keys;
        var values = dictionary.Values;
        await Assert.That(ReferenceEquals(keys, backing.Keys)).IsTrue();
        await Assert.That(ReferenceEquals(values, backing.Values)).IsTrue();
        await Assert.That(dictionary.IsReadOnly).IsFalse();
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.TryGetValue(english, out var missing)).IsFalse();
        await Assert.That(missing is null).IsTrue();
        await Assert.That(dictionary.ContainsKey(english)).IsFalse();
        await Assert.That(dictionary.Remove(english)).IsFalse();
        dictionary.Add(english, EnglishName);
        dictionary.Add(new(french, FrenchName));
        await Assert.That(keys.Count).IsEqualTo(ShiftedBound);
        await Assert.That(values.Contains(FrenchName)).IsTrue();
        await Assert.That(dictionary.TryGetValue(english, out var name)).IsTrue();
        await Assert.That(name).IsEqualTo(EnglishName);
        await Assert.That(dictionary[english]).IsEqualTo(EnglishName);
        await Assert.That(dictionary.Contains(new(english, EnglishName))).IsTrue();
        await Assert.That(dictionary.Contains(new(english, FrenchName))).IsFalse();
        await Assert.That(dictionary.Remove(new KeyValuePair<XmlLanguage, string>(english, FrenchName))).IsFalse();
        await Assert.That(Capture(() => dictionary.Add(english, EnglishName)) is ArgumentException).IsTrue();
        dictionary[english] = string.Empty;
        await Assert.That(backing[english]).IsEqualTo(string.Empty);
        await Assert.That(dictionary.Remove(new KeyValuePair<XmlLanguage, string>(english, string.Empty))).IsTrue();
        await Assert.That(dictionary.Remove(new KeyValuePair<XmlLanguage, string>(english, string.Empty))).IsFalse();
        await Assert.That(dictionary.Remove(french)).IsTrue();
        backing[english] = EnglishName;
        await Assert.That(dictionary.ContainsKey(english)).IsTrue();
        dictionary[french] = FrenchName;
        await Assert.That(dictionary.Select(static pair => pair.Key).SequenceEqual(backing.Keys)).IsTrue();
        using (var iterator = dictionary.GetEnumerator())
        {
            await Assert.That(iterator.GetType()).IsEqualTo(backing.GetEnumerator().GetType());
            await Assert.That(iterator.MoveNext()).IsTrue();
            backing.Add(XmlLanguage.Empty, "Invariant");
            await Assert.That(Capture(() => iterator.MoveNext()) is InvalidOperationException).IsTrue();
        }

        dictionary.Clear();
        dictionary.Clear();
        await Assert.That(keys.Count).IsEqualTo(0);
        await Assert.That(values.Count).IsEqualTo(0);
        await Assert.That(backing.Count).IsEqualTo(0);
    }

    /// <summary>String keys normalize through XmlLanguage while unsupported lookups are harmless.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NongenericConversionsAndValidationOrder()
    {
        var dictionary = Create(new Dictionary<XmlLanguage, string>());
        var map = (IDictionary)dictionary;
        var english = XmlLanguage.GetLanguage(EnglishTag);
        map.Add("EN-us", EnglishName);
        map[XmlLanguage.GetLanguage(FrenchTag)] = FrenchName;
        map[string.Empty] = string.Empty;
        await Assert.That(map[english]).IsEqualTo(EnglishName);
        await Assert.That(map[EnglishTag]).IsEqualTo(EnglishName);
        await Assert.That(map[string.Empty]).IsEqualTo(string.Empty);
        await Assert.That(map.Contains(english)).IsTrue();
        await Assert.That(map.Contains(FrenchTag)).IsTrue();
        await Assert.That(map.Contains("de")).IsFalse();
        await Assert.That(Capture(() => _ = map["de"]) is KeyNotFoundException).IsTrue();
        foreach (var key in new object?[] { null, 1, new object() })
        {
            await Assert.That(map[key!] is null).IsTrue();
            await Assert.That(map.Contains(key!)).IsFalse();
            map.Remove(key!);
        }

        foreach (var operation in new Action[]
        {
            () => _ = map[InvalidTag], () => map.Contains(InvalidTag), () => map.Remove(InvalidTag),
            () => map.Add(InvalidTag, null), () => map[InvalidTag] = null,
        })
        {
            await Assert.That(Capture(operation) is ArgumentException { ParamName: "ietfLanguageTag" }).IsTrue();
        }

        await AssertParameter(() => map.Add(null!, null), typeof(ArgumentNullException), "key");
        await AssertParameter(() => map[null!] = null, typeof(ArgumentNullException), "key");
        await AssertParameter(() => map.Add(1, null), typeof(ArgumentException), "key");
        await AssertParameter(() => map[1] = null, typeof(ArgumentException), "key");
        await AssertParameter(() => map.Add("de", null), typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => map["de"] = null, typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => map.Add("de", 1), typeof(ArgumentException), ValueParameterName);
        await AssertParameter(() => map["de"] = 1, typeof(ArgumentException), ValueParameterName);
        await AssertParameter(() => dictionary.Add(null!, null!), typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => dictionary[null!] = null!, typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => dictionary.Add(new(english, null!)), typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => dictionary.Add(null!, EnglishName), typeof(ArgumentNullException), "key");
        await AssertParameter(() => dictionary[null!] = EnglishName, typeof(ArgumentNullException), "key");
        await AssertParameter(() => _ = dictionary[null!], typeof(ArgumentNullException), "key");
        await AssertParameter(() => dictionary.ContainsKey(null!), typeof(ArgumentNullException), "key");
        await AssertParameter(() => dictionary.TryGetValue(null!, out _), typeof(ArgumentNullException), "key");
        await AssertParameter(() => dictionary.Remove((XmlLanguage)null!), typeof(ArgumentNullException), "key");
        await Assert.That(dictionary.Count).IsEqualTo(ShiftedBound + 1);
        map.Remove("de");
        map.Remove(english);
        map.Remove(FrenchTag);
        await Assert.That(map.Contains(english)).IsFalse();
        await Assert.That(dictionary.Count).IsEqualTo(1);
        map.Clear();
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Real BCL read-only backing controls mutations while wrapper validation remains first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RealReadOnlyBackingDelegatesAllOperations()
    {
        var english = XmlLanguage.GetLanguage(EnglishTag);
        var backing = new Dictionary<XmlLanguage, string> { [english] = EnglishName };
        var readOnly = new ReadOnlyDictionary<XmlLanguage, string>(backing);
        var dictionary = Create(readOnly);
        var map = (IDictionary)dictionary;
        var collection = (ICollection)dictionary;
        await Assert.That(dictionary.IsReadOnly).IsTrue();
        await Assert.That(map.IsReadOnly).IsTrue();
        await Assert.That(map.IsFixedSize).IsFalse();
        await Assert.That(collection.IsSynchronized).IsFalse();
        await Assert.That(ReferenceEquals(collection.SyncRoot, readOnly)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary.Keys, readOnly.Keys)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary.Values, readOnly.Values)).IsTrue();
        await Assert.That(dictionary.Contains(new(english, EnglishName))).IsTrue();
        await Assert.That(dictionary.TryGetValue(english, out var name)).IsTrue();
        await Assert.That(name).IsEqualTo(EnglishName);
        await Assert.That(map[EnglishTag]).IsEqualTo(EnglishName);
        foreach (var operation in new Action[]
        {
            () => dictionary.Add(english, EnglishName), () => dictionary.Add(new(english, EnglishName)),
            () => dictionary[english] = EnglishName, () => dictionary.Clear(), () => dictionary.Remove(english),
            () => dictionary.Remove(new KeyValuePair<XmlLanguage, string>(english, EnglishName)), () => map.Add(FrenchTag, FrenchName),
            () => map[FrenchTag] = FrenchName, () => map.Remove(EnglishTag), () => map.Remove(FrenchTag),
        })
        {
            await Assert.That(Capture(operation) is NotSupportedException).IsTrue();
        }

        await AssertParameter(() => dictionary.Add(english, null!), typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => dictionary[english] = null!, typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => map.Add(EnglishTag, null), typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => map[EnglishTag] = 1, typeof(ArgumentException), ValueParameterName);
        await AssertParameter(() => map.Add(1, null), typeof(ArgumentException), "key");
        await Assert.That(map.Contains(1)).IsFalse();
        map.Remove(1);
        map.Remove(null!);
        var pairs = new KeyValuePair<XmlLanguage, string>[1];
        dictionary.CopyTo(pairs, 0);
        await Assert.That(pairs[0]).IsEqualTo(new(english, EnglishName));
        var entries = new DictionaryEntry[1];
        collection.CopyTo(entries, 0);
        await Assert.That(entries[0].Value).IsEqualTo(EnglishName);
        backing[XmlLanguage.GetLanguage(FrenchTag)] = FrenchName;
        await Assert.That(dictionary.Count).IsEqualTo(ShiftedBound);
        await Assert.That(map.Keys.Count).IsEqualTo(ShiftedBound);
        await Assert.That(map.Values.Count).IsEqualTo(ShiftedBound);
    }

    /// <summary>Generic and nongeneric copying preserve strict bounds and DictionaryEntry representation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1100", Justification = "LINQ verifies copied element ordering and representation in this array contract test.")]
    [SuppressMessage("Performance", "PSH1020", Justification = "Canonical array-rank validation requires rectangular destination arrays.")]
    public async Task CopyValidationOrderAndArrayShapes()
    {
        foreach (var populated in new[] { false, true })
        {
            var backing = new Dictionary<XmlLanguage, string>();
            if (populated)
            {
                backing.Add(XmlLanguage.GetLanguage(EnglishTag), EnglishName);
                backing.Add(XmlLanguage.GetLanguage(FrenchTag), FrenchName);
            }

            var dictionary = Create(backing);
            var collection = (ICollection)dictionary;
            await AssertParameter(() => dictionary.CopyTo(null!, -1), typeof(ArgumentNullException), ArrayParameterName);
            await AssertParameter(() => collection.CopyTo(null!, -1), typeof(ArgumentNullException), ArrayParameterName);
            await AssertParameter(() => dictionary.CopyTo([], -1), typeof(ArgumentOutOfRangeException), IndexParameterName);
            await AssertParameter(() => collection.CopyTo(Array.Empty<object>(), -1), typeof(ArgumentOutOfRangeException), IndexParameterName);
            foreach (var index in new[] { 0, 1, int.MaxValue })
            {
                await AssertParameter(() => dictionary.CopyTo([], index), typeof(ArgumentException), null);
                await AssertParameter(() => collection.CopyTo(Array.Empty<object>(), index), typeof(ArgumentException), null);
            }

            await AssertParameter(() => dictionary.CopyTo(new KeyValuePair<XmlLanguage, string>[1], 1), typeof(ArgumentException), null);
            await AssertParameter(() => collection.CopyTo(new object[1], 1), typeof(ArgumentException), null);
            if (populated)
            {
                await AssertParameter(() => dictionary.CopyTo(new KeyValuePair<XmlLanguage, string>[ShiftedBound], 1), typeof(ArgumentException), null);
                await AssertParameter(() => collection.CopyTo(new string[ShiftedBound], 1), typeof(ArgumentException), null);
                await AssertParameter(() => collection.CopyTo(new object[1, 1], 0), typeof(ArgumentException), null);
            }

            var copyIndex = populated ? 1 : 0;
            var pairs = new KeyValuePair<XmlLanguage, string>[backing.Count + 1];
            dictionary.CopyTo(pairs, copyIndex);
            await Assert.That(pairs.Skip(1).SequenceEqual(backing)).IsTrue();
            var entries = new DictionaryEntry[backing.Count + 1];
            collection.CopyTo(entries, copyIndex);
            var objects = new object[backing.Count + 1];
            collection.CopyTo(objects, copyIndex);
            await Assert.That(entries.Skip(1).Select(static entry => entry.Key).SequenceEqual(backing.Keys.Cast<object>())).IsTrue();
            await Assert.That(objects.Skip(1).All(static item => item is DictionaryEntry)).IsTrue();
            await AssertParameter(() => collection.CopyTo(new object[ShiftedBound, ShiftedBound], 0), typeof(ArgumentException), null);
            await AssertParameter(() => collection.CopyTo(new string[backing.Count + 1], 0), typeof(ArgumentException), null);
            await AssertParameter(() => collection.CopyTo(new KeyValuePair<XmlLanguage, string>[backing.Count + 1], 0), typeof(ArgumentException), null);
            var shifted = Array.CreateInstance(typeof(object), [ShiftedBound + ShiftedBound], [ShiftedBound]);
            if (populated)
            {
                collection.CopyTo(shifted, ShiftedBound);
                await Assert.That(shifted.GetValue(ShiftedBound) is DictionaryEntry).IsTrue();
                await Assert.That(Capture(() => collection.CopyTo(shifted, 0)) is IndexOutOfRangeException).IsTrue();
            }
            else
            {
                collection.CopyTo(shifted, 0);
            }
        }
    }

    /// <summary>Nongeneric enumerators check every current slot and reset to fresh backing state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EntryAndViewEnumeratorsRetainCanonicalContextAndReset()
    {
        var backing = new Dictionary<XmlLanguage, string>();
        var dictionary = Create(backing);
        var map = (IDictionary)dictionary;
        foreach (var createIterator in new Func<IDictionaryEnumerator>[]
        {
            () => map.GetEnumerator(), () => (IDictionaryEnumerator)((IEnumerable)dictionary).GetEnumerator(),
            () => (IDictionaryEnumerator)map.Keys.GetEnumerator(), () => (IDictionaryEnumerator)map.Values.GetEnumerator(),
        })
        {
            var iterator = createIterator();
            await AssertInactive(iterator);
            await Assert.That(iterator.MoveNext()).IsFalse();
            await AssertInactive(iterator);
            backing[XmlLanguage.GetLanguage(EnglishTag)] = EnglishName;
            iterator.Reset();
            await AssertInactive(iterator);
            await Assert.That(iterator.MoveNext()).IsTrue();
            await Assert.That(iterator.Entry.Key).IsEqualTo(XmlLanguage.GetLanguage(EnglishTag));
            await Assert.That(iterator.Entry.Value).IsEqualTo(EnglishName);
            await Assert.That(iterator.Key).IsEqualTo(XmlLanguage.GetLanguage(EnglishTag));
            await Assert.That(iterator.Value).IsEqualTo(EnglishName);
            await Assert.That(iterator.Current is DictionaryEntry or XmlLanguage or string).IsTrue();
            await Assert.That(iterator.MoveNext()).IsFalse();
            await AssertInactive(iterator);
            backing[XmlLanguage.GetLanguage(FrenchTag)] = FrenchName;
            iterator.Reset();
            var count = 0;
            while (iterator.MoveNext())
            {
                count++;
            }

            await Assert.That(count).IsEqualTo(ShiftedBound);
            backing.Clear();
            iterator.Reset();
        }

        backing[XmlLanguage.GetLanguage(EnglishTag)] = EnglishName;
        var keys = map.Keys.GetEnumerator();
        var values = map.Values.GetEnumerator();
        await Assert.That(keys.MoveNext()).IsTrue();
        await Assert.That(values.MoveNext()).IsTrue();
        await Assert.That(keys.Current).IsEqualTo(XmlLanguage.GetLanguage(EnglishTag));
        await Assert.That(values.Current).IsEqualTo(EnglishName);
        var entries = ((IEnumerable)dictionary).GetEnumerator();
        await Assert.That(entries.MoveNext()).IsTrue();
        await Assert.That(entries.Current).IsEqualTo(new DictionaryEntry(XmlLanguage.GetLanguage(EnglishTag), EnglishName));
        backing[XmlLanguage.GetLanguage(FrenchTag)] = FrenchName;
        await Assert.That(Capture(() => entries.MoveNext()) is InvalidOperationException).IsTrue();
        entries.Reset();
        await Assert.That(entries.MoveNext()).IsTrue();
    }

    /// <summary>View copies defer all validation to SetValue and do nothing for empty views.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "Canonical view-copy behavior must be exercised with rectangular destination arrays.")]
    public async Task NongenericViewsAreLiveAndCopyWithoutEagerValidation()
    {
        var backing = new Dictionary<XmlLanguage, string>();
        var dictionary = Create(backing);
        var map = (IDictionary)dictionary;
        await Assert.That(((ICollection)dictionary).IsSynchronized).IsFalse();
        await Assert.That(ReferenceEquals(((ICollection)dictionary).SyncRoot, backing)).IsTrue();
        await Assert.That(map.IsFixedSize).IsFalse();
        await Assert.That(map.IsReadOnly).IsFalse();
        foreach (var view in new[] { map.Keys, map.Values })
        {
            await Assert.That(view.IsSynchronized).IsFalse();
            await Assert.That(ReferenceEquals(view.SyncRoot, backing)).IsTrue();
            await Assert.That(view.Count).IsEqualTo(0);
            view.CopyTo(null!, int.MinValue);
            view.CopyTo(Array.Empty<object>(), int.MaxValue);
            view.CopyTo(new object[1, 1], -1);
            backing[XmlLanguage.GetLanguage(EnglishTag)] = EnglishName;
            await Assert.That(view.Count).IsEqualTo(1);
            var output = new object[ShiftedBound];
            view.CopyTo(output, 1);
            await Assert.That(output[0] is null).IsTrue();
            await Assert.That(output[1] is XmlLanguage or string).IsTrue();
            await Assert.That(Capture(() => view.CopyTo(null!, 0)) is NullReferenceException).IsTrue();
            await Assert.That(Capture(() => view.CopyTo(new object[1], -1)) is IndexOutOfRangeException).IsTrue();
            await Assert.That(Capture(() => view.CopyTo(new object[1], 1)) is IndexOutOfRangeException).IsTrue();
            await Assert.That(Capture(() => view.CopyTo(new object[1, 1], 0)) is ArgumentException).IsTrue();
            var shifted = Array.CreateInstance(typeof(object), [1], [ShiftedBound]);
            view.CopyTo(shifted, ShiftedBound);
            await Assert.That(shifted.GetValue(ShiftedBound) is not null).IsTrue();
            backing.Clear();
            await Assert.That(view.Count).IsEqualTo(0);
        }

        backing[XmlLanguage.GetLanguage(EnglishTag)] = EnglishName;
        var languageOutput = new XmlLanguage[1];
        map.Keys.CopyTo(languageOutput, 0);
        await Assert.That(languageOutput[0]).IsEqualTo(XmlLanguage.GetLanguage(EnglishTag));
        var stringOutput = new string[1];
        map.Values.CopyTo(stringOutput, 0);
        await Assert.That(stringOutput[0]).IsEqualTo(EnglishName);
        await Assert.That(Capture(() => map.Keys.CopyTo(new int[1], 0)) is InvalidCastException).IsTrue();
        await Assert.That(Capture(() => map.Values.CopyTo(new int[1], 0)) is InvalidCastException).IsTrue();
        await Assert.That(ReferenceEquals(map.Keys, map.Keys)).IsFalse();
        await Assert.That(ReferenceEquals(map.Values, map.Values)).IsFalse();
    }

    /// <summary>Null backing and existing null values retain canonical deferred validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreexistingNullValuesDelegateWithoutRevalidation()
    {
        var nullBacked = Create(null!);
        var nullMap = (IDictionary)nullBacked;
        await Assert.That(((ICollection)nullBacked).SyncRoot is null).IsTrue();
        await Assert.That(nullMap.IsFixedSize).IsFalse();
        await Assert.That(((ICollection)nullBacked).IsSynchronized).IsFalse();
        await Assert.That(nullMap[1] is null).IsTrue();
        await Assert.That(nullMap.Contains(null!)).IsFalse();
        nullMap.Remove(1);
        await Assert.That(nullMap.Keys.SyncRoot is null).IsTrue();
        await Assert.That(nullMap.Values.SyncRoot is null).IsTrue();
        await Assert.That(Capture(() => _ = nullBacked.Count) is NullReferenceException).IsTrue();
        await Assert.That(Capture(() => nullBacked.GetEnumerator()) is NullReferenceException).IsTrue();
        await Assert.That(Capture(() => nullMap.GetEnumerator()) is NullReferenceException).IsTrue();
        await AssertParameter(() => nullBacked.Add(null!, null!), typeof(ArgumentNullException), ValueParameterName);
        await AssertParameter(() => nullMap.Add(null!, null), typeof(ArgumentNullException), "key");
        await AssertParameter(() => nullBacked.CopyTo([], 0), typeof(ArgumentException), null);

        var english = XmlLanguage.GetLanguage(EnglishTag);
        var backing = new Dictionary<XmlLanguage, string> { [english] = null! };
        var dictionary = Create(backing);
        var map = (IDictionary)dictionary;
        await Assert.That(dictionary.ContainsKey(english)).IsTrue();
        await Assert.That(dictionary.TryGetValue(english, out var value)).IsTrue();
        await Assert.That(value is null).IsTrue();
        await Assert.That(dictionary[english] is null).IsTrue();
        await Assert.That(map[EnglishTag] is null).IsTrue();
        await Assert.That(map.Contains(EnglishTag)).IsTrue();
        await Assert.That(dictionary.Contains(new(english, null!))).IsTrue();
        var pairs = new KeyValuePair<XmlLanguage, string>[1];
        dictionary.CopyTo(pairs, 0);
        await Assert.That(pairs[0].Key).IsEqualTo(english);
        await Assert.That(pairs[0].Value is null).IsTrue();
        var iterator = map.GetEnumerator();
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(iterator.Value is null).IsTrue();
        await Assert.That(iterator.Entry.Value is null).IsTrue();
        var values = map.Values.GetEnumerator();
        await Assert.That(values.MoveNext()).IsTrue();
        await Assert.That(values.Current is null).IsTrue();
        var destination = new string[1];
        map.Values.CopyTo(destination, 0);
        await Assert.That(destination[0] is null).IsTrue();
        await Assert.That(dictionary.Remove(new KeyValuePair<XmlLanguage, string>(english, null!))).IsTrue();
        await Assert.That(backing.Count).IsEqualTo(0);
    }

    /// <summary>All six diagnostic branches use canonical neutral and satellite values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "The canonical array-rank diagnostic requires a rectangular destination array.")]
    [SuppressMessage("Maintainability", "SST1523", Justification = "The complete diagnostic vectors share one culture-restoring scope for the canonical satellite and fallback contract.")]
    public async Task DiagnosticsUseEveryCanonicalSatelliteAndParentFallback()
    {
        var previousUi = CultureInfo.CurrentUICulture;
        var previousFormatting = CultureInfo.CurrentCulture;
        var expected = new ResourceManager(
            "RPF.Presentation.Tests.LanguageSpecificStringDictionaryExpectedResources",
            typeof(LanguageSpecificStringDictionaryTests).Assembly);
        var actual = new ResourceManager(
            "System.Windows.Media.LanguageSpecificStringDictionaryResources",
            typeof(LanguageSpecificStringDictionary).Assembly);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (var name in new[]
            {
                string.Empty, "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant", "fr-FR", "ar-SA",
            })
            {
                var culture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = culture;
                var dictionary = Create(new Dictionary<XmlLanguage, string>
                {
                    [XmlLanguage.GetLanguage(EnglishTag)] = EnglishName,
                    [XmlLanguage.GetLanguage(FrenchTag)] = FrenchName,
                });
                var collection = (ICollection)dictionary;
                var map = (IDictionary)dictionary;
                var cases = new (string Key, Action Operation, object[] Arguments, string? Parameter)[]
                {
                    ("Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength", () => dictionary.CopyTo([], 0), [IndexParameterName, ArrayParameterName], null),
                    ("Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength", () => collection.CopyTo(Array.Empty<object>(), 0), [IndexParameterName, ArrayParameterName], null),
                    ("Collection_CopyTo_NumberOfElementsExceedsArrayLength", () => dictionary.CopyTo(new KeyValuePair<XmlLanguage, string>[ShiftedBound], 1), [1, ArrayParameterName], null),
                    ("Collection_CopyTo_NumberOfElementsExceedsArrayLength", () => collection.CopyTo(new object[ShiftedBound], 1), [1, ArrayParameterName], null),
                    ("Collection_CopyTo_ArrayCannotBeMultidimensional", () => collection.CopyTo(new object[ShiftedBound, ShiftedBound], 0), [], null),
                    ("CannotConvertType", () => collection.CopyTo(new string[ShiftedBound], 0), [typeof(DictionaryEntry), typeof(string)], null),
                    ("CannotConvertType", () => map.Add(1, EnglishName), [typeof(int), typeof(XmlLanguage)], "key"),
                    ("UnexpectedParameterType", () => map.Add("de", 1), [typeof(int), typeof(string)], ValueParameterName),
                };
                foreach (var item in cases)
                {
                    var template = expected.GetString(item.Key, culture)!;
                    await Assert.That(actual.GetString(item.Key, culture)).IsEqualTo(template);
                    var error = Capture(item.Operation);
                    var message = string.Format(CultureInfo.CurrentCulture, template, item.Arguments);
                    await Assert.That(error!.Message).IsEqualTo(new ArgumentException(message, item.Parameter).Message);
                }

                var iterator = map.GetEnumerator();
                var context = Capture(() => _ = iterator.Current);
                await Assert.That(context!.Message).IsEqualTo(expected.GetString("Enumerator_VerifyContext", culture));
                if (name.Length == 0 || !name.Contains('-', StringComparison.Ordinal) || name is "pt-BR" or "zh-Hans" or "zh-Hant")
                {
                    await Assert.That(actual.GetResourceSet(culture, true, false) is not null).IsTrue();
                    await Assert.That(expected.GetResourceSet(culture, true, false) is not null).IsTrue();
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previousFormatting;
        }
    }

    /// <summary>Constructs the real internal wrapper without exposing a public factory.</summary>
    /// <param name="backing">The real mutable or BCL read-only dictionary.</param>
    /// <returns>The wrapper instance.</returns>
    private static LanguageSpecificStringDictionary Create(IDictionary<XmlLanguage, string> backing) =>
        (LanguageSpecificStringDictionary)Activator.CreateInstance(
            typeof(LanguageSpecificStringDictionary),
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            args: [backing],
            culture: CultureInfo.InvariantCulture)!;

    /// <summary>Captures an operation's real exception for exact type and parameter checks.</summary>
    /// <param name="operation">The operation to invoke.</param>
    /// <returns>The exception, or null on success.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Checks an exact BCL argument exception type and parameter.</summary>
    /// <param name="operation">The invalid operation.</param>
    /// <param name="expectedType">The exact exception type.</param>
    /// <param name="parameter">The expected parameter name, including null.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertParameter(Action operation, Type expectedType, string? parameter)
    {
        var error = Capture(operation);
        await Assert.That(error?.GetType()).IsEqualTo(expectedType);
        await Assert.That((error as ArgumentException)?.ParamName).IsEqualTo(parameter);
    }

    /// <summary>Checks all nongeneric current members before or after traversal.</summary>
    /// <param name="iterator">The dictionary or view enumerator.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertInactive(IDictionaryEnumerator iterator)
    {
        foreach (var operation in new Action[]
        {
            () => _ = iterator.Current, () => _ = iterator.Entry, () => _ = iterator.Key, () => _ = iterator.Value,
        })
        {
            await Assert.That(Capture(operation) is InvalidOperationException).IsTrue();
        }
    }
}
