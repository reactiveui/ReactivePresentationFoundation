// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the canonical sparse dictionary, conversion and live enumerator contracts.</summary>
[NotInParallel]
public sealed class CharacterMetricsDictionaryTests
{
    /// <summary>A character code in the first page.</summary>
    private const int FirstCode = 0x41;

    /// <summary>A second character code in the first page.</summary>
    private const int SecondCode = 0x42;

    /// <summary>A character code at the start of the second page.</summary>
    private const int NextPageCode = 0x100;

    /// <summary>A character code in a later sparse page.</summary>
    private const int SparseCode = 0xF305;

    /// <summary>The largest device-font character code.</summary>
    private const int LastDeviceCode = 0xFFFF;

    /// <summary>The first supplementary character code.</summary>
    private const int SupplementaryCode = 0x10000;

    /// <summary>The largest code accepted by key conversion and lookup range checks.</summary>
    private const int LastScalar = 0x10FFFF;

    /// <summary>The first value beyond the Unicode range.</summary>
    private const int BeyondUnicode = 0x110000;

    /// <summary>The length of each sparse character page.</summary>
    private const int PageLength = 0x100;

    /// <summary>The last table page index.</summary>
    private const int LastPageIndex = 0xFF;

    /// <summary>The number of codes used by the ordering sample.</summary>
    private const int SampleCount = 5;

    /// <summary>The character offset used to expose canonical live traversal across missing pages.</summary>
    private const int LiveOffset = 5;

    /// <summary>The total number of inherited generic and nongeneric collection interfaces.</summary>
    private const int InterfaceCount = 6;

    /// <summary>The number of public dictionary properties.</summary>
    private const int PropertyCount = 5;

    /// <summary>The first surrogate code unit accepted by device-font storage.</summary>
    private const int FirstSurrogateCode = 0xD800;

    /// <summary>The final surrogate code unit accepted by device-font storage.</summary>
    private const int LastSurrogateCode = 0xDFFF;

    /// <summary>The character code represented by mixed-case hexadecimal samples.</summary>
    private const int MixedCaseCode = 0xABCD;

    /// <summary>An unallocated page's initial character code.</summary>
    private const int MissingPageCode = 0x200;

    /// <summary>The entry count after the two distinct nongeneric writes.</summary>
    private const int NongenericEntryCount = 2;

    /// <summary>The second entry's index when copying begins at index one.</summary>
    private const int SecondCopiedIndex = 2;

    /// <summary>The extent of each dimension in the invalid-rank array sample.</summary>
    private const int MatrixDimensionLength = 2;

    /// <summary>The nonzero lower bound of the shifted destination array.</summary>
    private const int ShiftedLowerBound = 2;

    /// <summary>The virtual equality calls made by the four nonnull membership probes.</summary>
    private const int ContainsEqualityCallCount = 4;

    /// <summary>The value parameter name used by null-value diagnostics.</summary>
    private const string ValueParameter = "value";

    /// <summary>The array parameter name used by copy diagnostics.</summary>
    private const string ArrayParameter = "array";

    /// <summary>The index parameter name used by copy diagnostics.</summary>
    private const string IndexParameter = "index";

    /// <summary>The hexadecimal string for the first supplementary character code.</summary>
    private const string SupplementaryCodeText = "10000";

    /// <summary>The canonical resource key for a type-conversion failure.</summary>
    private const string CannotConvertTypeResource = "CannotConvertType";

    /// <summary>Empty collections expose the complete mutable collection surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySurfaceAndSparsePageAllocation()
    {
        var dictionary = Create();
        var nongeneric = (IDictionary)dictionary;
        var collection = (ICollection)dictionary;
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.IsReadOnly).IsFalse();
        await Assert.That(nongeneric.IsReadOnly).IsFalse();
        await Assert.That(nongeneric.IsFixedSize).IsFalse();
        await Assert.That(collection.IsSynchronized).IsFalse();
        await Assert.That(ReferenceEquals(collection.SyncRoot, dictionary)).IsTrue();
        await Assert.That(dictionary.Keys.Count).IsEqualTo(0);
        await Assert.That(dictionary.Values.Count).IsEqualTo(0);
        await Assert.That(nongeneric.Keys.Count).IsEqualTo(0);
        await Assert.That(nongeneric.Values.Count).IsEqualTo(0);
        await Assert.That(GetPage(dictionary, int.MinValue) is null).IsTrue();
        await Assert.That(dictionary.TryGetValue(FirstCode, out var missing)).IsFalse();
        await Assert.That(missing is null).IsTrue();
        await Assert.That(dictionary[FirstCode] is null).IsTrue();
        await Assert.That(dictionary.ContainsKey(FirstCode)).IsFalse();
        await Assert.That(dictionary.Remove(FirstCode)).IsFalse();
        dictionary.CopyTo(new KeyValuePair<int, CharacterMetrics>[1], 0);
        collection.CopyTo(new DictionaryEntry[1], 0);
        collection.CopyTo(new object[1], 0);
        using (var iterator = dictionary.GetEnumerator())
        {
            await Assert.That(iterator.MoveNext()).IsFalse();
            await Assert.That(iterator.MoveNext()).IsFalse();
        }

        var metrics = new CharacterMetrics("1,2");
        dictionary.Add(LastDeviceCode, metrics);
        await Assert.That(GetPage(dictionary, 0) is null).IsTrue();
        await Assert.That(dictionary[MissingPageCode] is null).IsTrue();
        await Assert.That(dictionary.TryGetValue(MissingPageCode, out var unallocated)).IsFalse();
        await Assert.That(unallocated is null).IsTrue();
        await Assert.That(GetPage(dictionary, LastPageIndex)!.Length).IsEqualTo(PageLength);
        await Assert.That(ReferenceEquals(GetPage(dictionary, LastPageIndex)![LastPageIndex], metrics)).IsTrue();
        await Assert.That(Capture(() => _ = GetPage(dictionary, PageLength)) is TargetInvocationException { InnerException: IndexOutOfRangeException }).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(1);
        await Assert.That(dictionary.Count).IsEqualTo(1);
        await Assert.That(dictionary.Remove(LastDeviceCode)).IsTrue();
        await Assert.That(GetPage(dictionary, LastPageIndex) is not null).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        dictionary.Clear();
        dictionary.Clear();
        await Assert.That(GetPage(dictionary, LastPageIndex) is null).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>All generic mutations share sparse storage and retain metric object identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericMutationsCountsAndSnapshotCollections()
    {
        var dictionary = Create();
        var first = new CharacterMetrics("1,2");
        var replacement = new CharacterMetrics("3,4");
        foreach (var code in new[] { LastDeviceCode, FirstCode, SparseCode, NextPageCode, 0 })
        {
            dictionary.Add(new(code, first));
        }

        await Assert.That(dictionary.Count).IsEqualTo(SampleCount);
        int[] expected = [0, FirstCode, NextPageCode, SparseCode, LastDeviceCode];
        await Assert.That(EnumerateKeys(dictionary).SequenceEqual(expected)).IsTrue();
        await Assert.That(dictionary.Keys.SequenceEqual(expected)).IsTrue();
        await Assert.That(AllValuesReferenceEqual(dictionary.Values, first)).IsTrue();
        var keys = dictionary.Keys;
        var values = dictionary.Values;
        ((int[])keys)[0] = int.MinValue;
        ((CharacterMetrics[])values)[0] = replacement;
        await Assert.That(dictionary.ContainsKey(0)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[0], first)).IsTrue();
        dictionary[FirstCode] = replacement;
        dictionary[SecondCode] = replacement;
        await Assert.That(dictionary.Count).IsEqualTo(SampleCount + 1);
        await Assert.That(keys.Count).IsEqualTo(SampleCount);
        await Assert.That(values.Count).IsEqualTo(SampleCount);
        await Assert.That(dictionary.TryGetValue(FirstCode, out var actual)).IsTrue();
        await Assert.That(ReferenceEquals(actual, replacement)).IsTrue();
        await Assert.That(Capture(() => dictionary.Add(FirstCode, first)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => dictionary.Add(new(FirstCode, first))) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(SampleCount + 1);
        await Assert.That(ReferenceEquals(dictionary[FirstCode], replacement)).IsTrue();
        await Assert.That(dictionary.Remove(FirstCode)).IsTrue();
        await Assert.That(dictionary.Remove(FirstCode)).IsFalse();
        await Assert.That(dictionary.Remove(NextPageCode + 1)).IsFalse();
        await Assert.That(dictionary.Remove(MissingPageCode)).IsFalse();
        await Assert.That(dictionary.Count).IsEqualTo(SampleCount);
        dictionary.Clear();
        dictionary[FirstCode] = first;
        await Assert.That(dictionary.Count).IsEqualTo(1);
    }

    /// <summary>Pair matching uses CharacterMetrics equality, including its baseline asymmetry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PairMembershipAndRemovalUseValueEquality()
    {
        var dictionary = Create();
        var stored = new CharacterMetrics("1,2,3");
        var baselineDifferent = new CharacterMetrics("1,2,4");
        var different = new CharacterMetrics("2,2");
        var nullPair = new KeyValuePair<int, CharacterMetrics>(FirstCode, null!);
        await Assert.That(dictionary.Contains(new(FirstCode, stored))).IsFalse();
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(FirstCode, stored))).IsFalse();
        dictionary.Add(FirstCode, stored);
        await Assert.That(dictionary.Contains(nullPair)).IsFalse();
        await Assert.That(dictionary.Remove(nullPair)).IsFalse();
        await Assert.That(dictionary.Contains(new(FirstCode, different))).IsFalse();
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(FirstCode, different))).IsFalse();
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(SecondCode, stored))).IsFalse();
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(NextPageCode, stored))).IsFalse();
        await Assert.That(dictionary.Contains(new(FirstCode, baselineDifferent))).IsTrue();
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(FirstCode, baselineDifferent))).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(0);

        dictionary.Clear();
        var nullMatching = new NullMatchingMetrics();
        await Assert.That(dictionary.Contains(new(FirstCode, nullMatching))).IsTrue();
        await Assert.That(nullMatching.EqualityCalls).IsEqualTo(1);
        dictionary.Add(FirstCode, stored);
        await Assert.That(dictionary.Contains(new(SecondCode, nullMatching))).IsTrue();
        await Assert.That(dictionary.Contains(new(NextPageCode, nullMatching))).IsTrue();
        await Assert.That(dictionary.Contains(new(FirstCode, nullMatching))).IsFalse();
        await Assert.That(nullMatching.EqualityCalls).IsEqualTo(ContainsEqualityCallCount);
        await Assert.That(dictionary.Contains(new(SupplementaryCode, null!))).IsFalse();
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(SupplementaryCode, null!))).IsFalse();
        await Assert.That(nullMatching.EqualityCalls).IsEqualTo(ContainsEqualityCallCount);
        dictionary[FirstCode] = nullMatching;
        await Assert.That(dictionary.Remove(new KeyValuePair<int, CharacterMetrics>(FirstCode, stored))).IsFalse();
        await Assert.That(nullMatching.EqualityCalls).IsEqualTo(ContainsEqualityCallCount + 1);
        await Assert.That(dictionary.Remove(FirstCode)).IsTrue();
        await Assert.That(nullMatching.EqualityCalls).IsEqualTo(ContainsEqualityCallCount + 1);
    }

    /// <summary>The generic setter validates BMP storage, while lookup retains the wider canonical guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeChecksAndValidationOrderPreserveCanonicalQuirks()
    {
        var dictionary = Create();
        var metrics = new CharacterMetrics();
        foreach (var key in new[] { -1, SupplementaryCode, LastScalar, BeyondUnicode, int.MaxValue })
        {
            var error = Capture(() => dictionary.Add(key, metrics));
            await Assert.That(error is ArgumentOutOfRangeException).IsTrue();
            await Assert.That(((ArgumentException)error!).ParamName).IsEqualTo($"'{key}' character is outside the Unicode code point range.");
            await Assert.That(Capture(() => dictionary[key] = null!) is ArgumentOutOfRangeException).IsTrue();
        }

        await Assert.That(Capture(() => dictionary.Add(0, null!)) is ArgumentNullException { ParamName: ValueParameter }).IsTrue();
        await Assert.That(Capture(() => dictionary[0] = null!) is ArgumentNullException { ParamName: ValueParameter }).IsTrue();
        foreach (var key in new[] { -1, SupplementaryCode, LastScalar, BeyondUnicode })
        {
            await Assert.That(dictionary[key] is null).IsTrue();
            await Assert.That(dictionary.ContainsKey(key)).IsFalse();
            await Assert.That(dictionary.Remove(key)).IsFalse();
            await Assert.That(dictionary.TryGetValue(key, out _)).IsFalse();
        }

        foreach (var key in new[] { 0, FirstSurrogateCode, LastSurrogateCode, LastDeviceCode })
        {
            dictionary[key] = metrics;
            await Assert.That(ReferenceEquals(dictionary[key], metrics)).IsTrue();
        }

        foreach (var key in new[] { SupplementaryCode, LastScalar })
        {
            await Assert.That(Capture(() => _ = dictionary[key]) is IndexOutOfRangeException).IsTrue();
            await Assert.That(Capture(() => dictionary.ContainsKey(key)) is IndexOutOfRangeException).IsTrue();
            await Assert.That(Capture(() => dictionary.Remove(key)) is IndexOutOfRangeException).IsTrue();
            await Assert.That(Capture(() => dictionary.TryGetValue(key, out _)) is IndexOutOfRangeException).IsTrue();
        }

        foreach (var key in new[] { -1, BeyondUnicode })
        {
            await Assert.That(dictionary[key] is null).IsTrue();
            await Assert.That(dictionary.Remove(key)).IsFalse();
        }

        dictionary.Clear();
        await Assert.That(dictionary[SupplementaryCode] is null).IsTrue();
        await Assert.That(dictionary.Remove(SupplementaryCode)).IsFalse();
    }

    /// <summary>Nongeneric reads require integer keys, while writes convert strings and overwrite duplicates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NongenericCollectionConvertsOnlyWritesAndOverwrites()
    {
        var dictionary = Create();
        var nongeneric = (IDictionary)dictionary;
        var first = new CharacterMetrics("1,2");
        var replacement = new CharacterMetrics("3,4");
        nongeneric.Add(" 0041 ", first);
        await Assert.That(ReferenceEquals(dictionary[FirstCode], first)).IsTrue();
        nongeneric.Add(FirstCode, replacement);
        await Assert.That(ReferenceEquals(dictionary[FirstCode], replacement)).IsTrue();
        nongeneric["0042"] = first;
        nongeneric[FirstCode] = first;
        await Assert.That(dictionary.Count).IsEqualTo(NongenericEntryCount);
        await Assert.That(ReferenceEquals(nongeneric[FirstCode], first)).IsTrue();
        foreach (var key in new object?[] { null, "0041", FirstCode.ToString(CultureInfo.InvariantCulture), (long)FirstCode, new object() })
        {
            await Assert.That(nongeneric[key!] is null).IsTrue();
            await Assert.That(nongeneric.Contains(key!)).IsFalse();
            nongeneric.Remove(key!);
        }

        await Assert.That(nongeneric.Contains(FirstCode)).IsTrue();
        await Assert.That(nongeneric.Contains(0)).IsFalse();
        int[] expectedCodes = [FirstCode, SecondCode];
        await Assert.That(EnumerateIntegerKeys(nongeneric.Keys).SequenceEqual(expectedCodes)).IsTrue();
        await Assert.That(AllValuesReferenceEqual(nongeneric.Values, first)).IsTrue();
        nongeneric.Remove(FirstCode);
        nongeneric.Remove(FirstCode);
        await Assert.That(nongeneric.Contains(FirstCode)).IsFalse();
        nongeneric.Clear();
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Hexadecimal keys retain ASCII-space handling, unchecked overflow and precise error precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyConversionGrammarOverflowAndValueFailures()
    {
        var dictionary = Create();
        var nongeneric = (IDictionary)dictionary;
        var metrics = new CharacterMetrics();
        foreach (var text in new[] { "41", "0041", " 0041 ", "100000041", "00000000000000000041" })
        {
            nongeneric[text] = metrics;
            await Assert.That(ReferenceEquals(dictionary[FirstCode], metrics)).IsTrue();
        }

        foreach (var text in new[] { "aBcD", "AbCd", "  aBcD  " })
        {
            nongeneric[text] = metrics;
            await Assert.That(ReferenceEquals(dictionary[MixedCaseCode], metrics)).IsTrue();
        }

        nongeneric["100000000"] = metrics;
        await Assert.That(ReferenceEquals(dictionary[0], metrics)).IsTrue();
        foreach (var text in new[] { string.Empty, " ", "g", "0x41", "+41", "-1", "41z", "4 1", "41\t", "\t41", "\n41", "４１" })
        {
            await Assert.That(Capture(() => nongeneric.Add(text, metrics)) is ArgumentException { ParamName: "key" }).IsTrue();
        }

        foreach (var key in new object[] { -1, BeyondUnicode, "FFFFFFFF", "110000", "80000000", 1L, new object() })
        {
            await Assert.That(Capture(() => nongeneric.Add(key, metrics)) is ArgumentException { ParamName: "key" }).IsTrue();
        }

        await Assert.That(Capture(() => nongeneric.Add(null!, metrics)) is ArgumentNullException { ParamName: "key" }).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add(null!, null)) is ArgumentNullException { ParamName: "key" }).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add("bad key", null)) is ArgumentException { ParamName: "key" }).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add(FirstCode, null)) is ArgumentNullException { ParamName: ValueParameter }).IsTrue();
        await Assert.That(Capture(() => nongeneric[FirstCode] = null) is ArgumentNullException { ParamName: ValueParameter }).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add(FirstCode, "1,2")) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => nongeneric[FirstCode] = new()) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add(SupplementaryCodeText, metrics)) is ArgumentOutOfRangeException).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add("10FFFF", metrics)) is ArgumentOutOfRangeException).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add(SupplementaryCodeText, new())) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => nongeneric.Add(SupplementaryCodeText, null)) is ArgumentNullException { ParamName: ValueParameter }).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[FirstCode], metrics)).IsTrue();
    }

    /// <summary>Generic copies validate boundaries, write in order and retain partial writes on exhaustion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericCopyValidationOrderingAndPartialWrites()
    {
        var dictionary = Create();
        var first = new CharacterMetrics("1,2");
        var last = new CharacterMetrics("3,4");
        await Assert.That(Capture(() => dictionary.CopyTo(null!, -1)) is ArgumentNullException { ParamName: ArrayParameter }).IsTrue();
        await Assert.That(Capture(() => dictionary.CopyTo([], -1)) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
        await Assert.That(Capture(() => dictionary.CopyTo([], 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => dictionary.CopyTo(new KeyValuePair<int, CharacterMetrics>[1], 1)) is ArgumentException { ParamName: null }).IsTrue();
        dictionary.Add(LastDeviceCode, last);
        dictionary.Add(FirstCode, first);
        var partial = new KeyValuePair<int, CharacterMetrics>[1];
        await Assert.That(Capture(() => dictionary.CopyTo(partial, 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(partial[0].Key).IsEqualTo(FirstCode);
        await Assert.That(ReferenceEquals(partial[0].Value, first)).IsTrue();
        var full = new KeyValuePair<int, CharacterMetrics>[SampleCount];
        dictionary.CopyTo(full, 1);
        await Assert.That(full[0].Value is null).IsTrue();
        await Assert.That(full[1].Key).IsEqualTo(FirstCode);
        await Assert.That(full[SecondCopiedIndex].Key).IsEqualTo(LastDeviceCode);
        await Assert.That(ReferenceEquals(full[SecondCopiedIndex].Value, last)).IsTrue();
        await Assert.That(full[^1].Value is null).IsTrue();
        _ = dictionary.Remove(FirstCode);
        _ = dictionary.Remove(LastDeviceCode);
        dictionary.CopyTo(full, 0);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Nongeneric copying uses DictionaryEntry and validates capacity before rank and element type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "Invalid rank requires a multidimensional destination array.")]
    public async Task NongenericCopyArrayShapeBoundsAndAtomicCapacityValidation()
    {
        var dictionary = Create();
        var collection = (ICollection)dictionary;
        var metrics = new CharacterMetrics();
        await Assert.That(Capture(() => collection.CopyTo(null!, -1)) is ArgumentNullException { ParamName: ArrayParameter }).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(Array.Empty<object>(), -1)) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(Array.Empty<object>(), 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(new object[1], 1)) is ArgumentException { ParamName: null }).IsTrue();
        dictionary.Add(LastDeviceCode, metrics);
        dictionary.Add(FirstCode, metrics);
        var insufficient = new DictionaryEntry[1];
        await Assert.That(Capture(() => collection.CopyTo(insufficient, 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(insufficient[0].Value is null).IsTrue();
        var entries = new DictionaryEntry[SampleCount];
        collection.CopyTo(entries, 1);
        await Assert.That((int)entries[1].Key).IsEqualTo(FirstCode);
        await Assert.That((int)entries[SecondCopiedIndex].Key).IsEqualTo(LastDeviceCode);
        await Assert.That(ReferenceEquals(entries[1].Value, metrics)).IsTrue();
        var objects = new object[SampleCount];
        collection.CopyTo(objects, 1);
        await Assert.That(objects[0] is null).IsTrue();
        await Assert.That(objects[1] is DictionaryEntry entry && (int)entry.Key == FirstCode && ReferenceEquals(entry.Value, metrics)).IsTrue();
        await Assert.That(objects[SecondCopiedIndex] is DictionaryEntry last && (int)last.Key == LastDeviceCode).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(new object[MatrixDimensionLength, MatrixDimensionLength], 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(new string[SampleCount], 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(new KeyValuePair<int, CharacterMetrics>[SampleCount], 0)) is ArgumentException { ParamName: null }).IsTrue();
        int[] lengths = [SampleCount];
        int[] lowerBounds = [ShiftedLowerBound];
        var shifted = Array.CreateInstance(typeof(object), lengths, lowerBounds);
        await Assert.That(Capture(() => collection.CopyTo(shifted, 0)) is IndexOutOfRangeException).IsTrue();
        collection.CopyTo(shifted, ShiftedLowerBound);
        await Assert.That(shifted.GetValue(ShiftedLowerBound) is DictionaryEntry shiftedEntry && (int)shiftedEntry.Key == FirstCode).IsTrue();
        dictionary.Clear();
        await Assert.That(Capture(() => collection.CopyTo(new object[1, 1], 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => collection.CopyTo(new string[1], 0)) is ArgumentException { ParamName: null }).IsTrue();
    }

    /// <summary>Generic Current returns sentinel pairs while nongeneric current properties validate context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorInterfacesSentinelsResetAndDispose()
    {
        var dictionary = Create();
        var first = new CharacterMetrics("1,2");
        dictionary.Add(FirstCode, first);
        using var generic = dictionary.GetEnumerator();
        var iterator = (IDictionaryEnumerator)generic;
        await Assert.That(generic.Current.Key).IsEqualTo(-1);
        await Assert.That(generic.Current.Value is null).IsTrue();
        await AssertInvalidCurrent(iterator);
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(generic.Current.Key).IsEqualTo(FirstCode);
        await Assert.That(ReferenceEquals(generic.Current.Value, first)).IsTrue();
        await Assert.That((int)iterator.Key).IsEqualTo(FirstCode);
        await Assert.That(ReferenceEquals(iterator.Value, first)).IsTrue();
        await Assert.That((int)iterator.Entry.Key).IsEqualTo(FirstCode);
        await Assert.That(ReferenceEquals(iterator.Entry.Value, first)).IsTrue();
        await Assert.That(iterator.Current is DictionaryEntry current && (int)current.Key == FirstCode).IsTrue();
        generic.Dispose();
        await Assert.That(generic.Current.Key).IsEqualTo(FirstCode);
        iterator.Reset();
        await Assert.That(generic.Current.Key).IsEqualTo(-1);
        await Assert.That(ReferenceEquals(generic.Current.Value, first)).IsTrue();
        await Assert.That((int)iterator.Key).IsEqualTo(-1);
        await Assert.That((int)iterator.Entry.Key).IsEqualTo(-1);
        await Assert.That(ReferenceEquals(iterator.Value, first)).IsTrue();
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(iterator.MoveNext()).IsFalse();
        await Assert.That(iterator.MoveNext()).IsFalse();
        await Assert.That(generic.Current.Key).IsEqualTo(int.MaxValue);
        await Assert.That(generic.Current.Value is null).IsTrue();
        await AssertInvalidCurrent(iterator);
        iterator.Reset();
        await AssertInvalidCurrent(iterator);
        await Assert.That(iterator.MoveNext()).IsTrue();
        var untyped = ((IEnumerable)dictionary).GetEnumerator();
        await Assert.That(untyped.MoveNext()).IsTrue();
        await Assert.That(untyped.Current is DictionaryEntry entry && (int)entry.Key == FirstCode).IsTrue();
        (untyped as IDisposable)!.Dispose();
        var nongeneric = ((IDictionary)dictionary).GetEnumerator();
        await Assert.That(nongeneric.MoveNext()).IsTrue();
        await Assert.That((int)nongeneric.Key).IsEqualTo(FirstCode);
        (nongeneric as IDisposable)!.Dispose();
    }

    /// <summary>Enumerators observe later writes, never invalidate on mutation and do not restart after the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationIsLiveAndPreservesSparsePageOffsetCarry()
    {
        var dictionary = Create();
        var first = new CharacterMetrics("1,2");
        var replacement = new CharacterMetrics("3,4");
        dictionary.Add(FirstCode, first);
        dictionary.Add(NextPageCode, first);
        using var iterator = dictionary.GetEnumerator();
        await Assert.That(iterator.MoveNext()).IsTrue();
        dictionary[FirstCode] = replacement;
        await Assert.That(ReferenceEquals(iterator.Current.Value, first)).IsTrue();
        dictionary[NextPageCode] = replacement;
        dictionary.Add(SecondCode, replacement);
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(iterator.Current.Key).IsEqualTo(SecondCode);
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(iterator.Current.Key).IsEqualTo(NextPageCode);
        await Assert.That(ReferenceEquals(iterator.Current.Value, replacement)).IsTrue();
        _ = dictionary.Remove(NextPageCode);
        await Assert.That(ReferenceEquals(iterator.Current.Value, replacement)).IsTrue();
        await Assert.That(iterator.MoveNext()).IsFalse();
        dictionary.Add(LastDeviceCode, first);
        await Assert.That(iterator.MoveNext()).IsFalse();
        dictionary.Clear();
        dictionary.Add(LiveOffset - 1, first);
        using var sparse = dictionary.GetEnumerator();
        await Assert.That(sparse.MoveNext()).IsTrue();
        dictionary.Clear();
        dictionary.Add(NextPageCode, first);
        dictionary.Add(NextPageCode + LiveOffset, replacement);
        await Assert.That(sparse.MoveNext()).IsTrue();
        await Assert.That(sparse.Current.Key).IsEqualTo(NextPageCode + LiveOffset);
        await Assert.That(sparse.MoveNext()).IsFalse();
        using var cleared = dictionary.GetEnumerator();
        await Assert.That(cleared.MoveNext()).IsTrue();
        dictionary.Clear();
        await Assert.That(cleared.MoveNext()).IsFalse();
    }

    /// <summary>All eight diagnostic resources are reached for the neutral culture and thirteen satellites.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "The canonical array-rank diagnostic requires a multidimensional destination array.")]
    public async Task DiagnosticsUseEveryCanonicalSatelliteAndCurrentFormattingCulture()
    {
        var priorUI = CultureInfo.CurrentUICulture;
        var priorFormat = CultureInfo.CurrentCulture;
        var resources = new ResourceManager("System.Windows.Media.CharacterMetricsDictionaryResources", typeof(CharacterMetricsDictionary).Assembly);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (var name in new[] { string.Empty, "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant" })
            {
                var culture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = culture;
                var resourceSet = resources.GetResourceSet(culture, true, false);
                await Assert.That(resourceSet is not null).IsTrue();
                var dictionary = Create();
                var nongeneric = (IDictionary)dictionary;
                var metrics = new CharacterMetrics();
                dictionary.Add(FirstCode, metrics);
                var cases = new (Action Action, string Key, object[] Arguments, string? Parameter)[]
                {
                    (() => nongeneric.Add("g", metrics), "CannotConvertStringToType", ["g", "int"], "key"),
                    (() => nongeneric.Add(1L, metrics), CannotConvertTypeResource, [typeof(long), "int"], "key"),
                    (() => nongeneric.Add(FirstCode, "x"), CannotConvertTypeResource, [typeof(CharacterMetrics), typeof(string)], null),
                    (() => nongeneric.Add(-1, metrics), "CodePointOutOfRange", [-1], "key"),
                    (() => dictionary.Add(FirstCode, metrics), "CollectionDuplicateKey", [FirstCode], null),
                    (() => ((ICollection)dictionary).CopyTo(new object[MatrixDimensionLength, MatrixDimensionLength], 0), "Collection_CopyTo_ArrayCannotBeMultidimensional", [], null),
                    (() => dictionary.CopyTo([], 0), "Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength", [IndexParameter, ArrayParameter], null),
                    (() => ((ICollection)dictionary).CopyTo(Array.Empty<object>(), 0), "Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength", [IndexParameter, ArrayParameter], null),
                    (() => dictionary.CopyTo(new KeyValuePair<int, CharacterMetrics>[1], 0), "Collection_CopyTo_NumberOfElementsExceedsArrayLength", [0, ArrayParameter], null),
                    (() => ((ICollection)dictionary).CopyTo(new object[1], 0), "Collection_CopyTo_NumberOfElementsExceedsArrayLength", [0, ArrayParameter], null),
                    (() => ((ICollection)dictionary).CopyTo(new string[SampleCount], 0), CannotConvertTypeResource, [typeof(DictionaryEntry), typeof(string)], null),
                    (() => _ = ((IDictionary)dictionary).GetEnumerator().Current, "Enumerator_VerifyContext", [], null),
                };
                dictionary.Add(SecondCode, metrics);
                foreach (var item in cases)
                {
                    await AssertDiagnosticCase(resourceSet!, item);
                }

                var rangeFormat = resourceSet!.GetString("CodePointOutOfRange");
                var rangeError = Capture(() => dictionary.Add(SupplementaryCode, metrics));
                await Assert.That(rangeError is ArgumentOutOfRangeException).IsTrue();
                await Assert.That(((ArgumentException)rangeError!).ParamName).IsEqualTo(string.Format(CultureInfo.CurrentCulture, rangeFormat!, SupplementaryCode));
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = priorUI;
            CultureInfo.CurrentCulture = priorFormat;
        }
    }

    /// <summary>The type exposes no public constructor and retains all canonical interface and CLS declarations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMetadataKeepsCanonicalConstructorInterfacesAndAttributes()
    {
        var type = typeof(CharacterMetricsDictionary);
        await Assert.That(type.IsPublic && type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(InterfaceCount);
        await Assert.That(type.GetCustomAttribute<DefaultMemberAttribute>()!.MemberName).IsEqualTo("Item");
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(properties.Length).IsEqualTo(PropertyCount);
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            await Assert.That(method.IsVirtual && method.IsFinal).IsTrue();
        }

        foreach (var name in new[] { "GetEnumerator", "Add", "Contains", "Remove", "CopyTo" })
        {
            var method = GetSingleMetadataMethod(type, name);
            await Assert.That(method.GetCustomAttribute<CLSCompliantAttribute>() is { IsCompliant: false }).IsTrue();
        }

        foreach (var name in new[] { "Keys", "Values" })
        {
            await Assert.That(type.GetProperty(name)!.GetCustomAttribute<CLSCompliantAttribute>() is { IsCompliant: false }).IsTrue();
        }

        var copy = type.GetMethod("CopyTo")!;
        await Assert.That(copy.GetParameters()[0].Name).IsEqualTo(ArrayParameter);
        await Assert.That(copy.GetParameters()[1].Name).IsEqualTo(IndexParameter);
        var nullability = new NullabilityInfoContext();
        await Assert.That(nullability.Create(type.GetProperty("Item")!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(type.GetMethod("TryGetValue")!.GetParameters()[1]).WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Constructs through the genuine internal constructor without widening the product API.</summary>
    /// <returns>An empty dictionary.</returns>
    private static CharacterMetricsDictionary Create() => (CharacterMetricsDictionary)Activator.CreateInstance(typeof(CharacterMetricsDictionary), nonPublic: true)!;

    /// <summary>Inspects the internal sparse-page accessor without adding public test hooks.</summary>
    /// <param name="dictionary">The dictionary to inspect.</param>
    /// <param name="index">The page index.</param>
    /// <returns>The allocated page, or null.</returns>
    private static CharacterMetrics[]? GetPage(CharacterMetricsDictionary dictionary, int index) =>
        (CharacterMetrics[]?)typeof(CharacterMetricsDictionary).GetMethod(nameof(GetPage), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dictionary, [index]);

    /// <summary>Enumerates dictionary keys in the same order as its key-value entries.</summary>
    /// <param name="dictionary">The dictionary to enumerate.</param>
    /// <returns>The entry keys.</returns>
    private static IEnumerable<int> EnumerateKeys(CharacterMetricsDictionary dictionary)
    {
        foreach (var pair in dictionary)
        {
            yield return pair.Key;
        }
    }

    /// <summary>Enumerates nongeneric keys with the original integer cast.</summary>
    /// <param name="keys">The keys to enumerate.</param>
    /// <returns>The integer keys.</returns>
    private static IEnumerable<int> EnumerateIntegerKeys(ICollection keys)
    {
        foreach (int key in keys)
        {
            yield return key;
        }
    }

    /// <summary>Checks every metric value for reference identity, stopping at the first mismatch.</summary>
    /// <param name="values">The values to enumerate.</param>
    /// <param name="expected">The expected metric instance.</param>
    /// <returns>Whether every value has the expected identity.</returns>
    private static bool AllValuesReferenceEqual(IEnumerable values, CharacterMetrics expected)
    {
        foreach (CharacterMetrics? value in values)
        {
            if (!ReferenceEquals(value, expected))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks one canonical diagnostic against its current-culture resource format.</summary>
    /// <param name="resourceSet">The current UI culture's canonical resources.</param>
    /// <param name="item">The operation, resource key, format arguments and expected parameter.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDiagnosticCase(ResourceSet resourceSet, (Action Action, string Key, object[] Arguments, string? Parameter) item)
    {
        var format = resourceSet.GetString(item.Key);
        await Assert.That(format is not null).IsTrue();
        var expected = string.Format(CultureInfo.CurrentCulture, format!, item.Arguments);
        var error = Capture(item.Action);
        await Assert.That(error is not null).IsTrue();
        if (error is ArgumentException argument)
        {
            await Assert.That(argument.ParamName).IsEqualTo(item.Parameter);
            await Assert.That(argument.Message.StartsWith(expected, StringComparison.Ordinal)).IsTrue();
        }
        else
        {
            await Assert.That(error is InvalidOperationException).IsTrue();
            await Assert.That(error!.Message).IsEqualTo(expected);
        }
    }

    /// <summary>Finds the single public method matching the canonical nongeneric metadata predicate.</summary>
    /// <param name="type">The dictionary type to inspect.</param>
    /// <param name="name">The public method name.</param>
    /// <returns>The single matching method.</returns>
    private static MethodInfo GetSingleMetadataMethod(Type type, string name)
    {
        MethodInfo? selected = null;
        foreach (var candidate in type.GetMethods())
        {
            if (candidate.Name == name && (name == "GetEnumerator" || candidate.GetParameters()[0].ParameterType != typeof(int)))
            {
                if (selected is not null)
                {
                    throw new InvalidOperationException();
                }

                selected = candidate;
            }
        }

        return selected ?? throw new InvalidOperationException();
    }

    /// <summary>Checks every nongeneric current-entry property in an invalid context.</summary>
    /// <param name="iterator">The enumerator to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertInvalidCurrent(IDictionaryEnumerator iterator)
    {
        await Assert.That(Capture(() => _ = iterator.Current) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(() => _ = iterator.Entry) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(() => _ = iterator.Key) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(() => _ = iterator.Value) is InvalidOperationException).IsTrue();
    }

    /// <summary>Captures an operation's exception for exact contract assertions.</summary>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>The exception, or null if the operation succeeds.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Observes virtual equality calls and deliberately matches a null lookup result.</summary>
    private sealed class NullMatchingMetrics : CharacterMetrics
    {
        /// <summary>Gets the number of virtual equality calls.</summary>
        public int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            ++EqualityCalls;
            return obj is null;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }
}
