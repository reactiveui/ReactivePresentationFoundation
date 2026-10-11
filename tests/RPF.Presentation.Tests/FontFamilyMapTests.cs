// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises publicly constructed maps and their canonical parser and storage contracts.</summary>
[NotInParallel]
[SuppressMessage("Maintainability", "SST1471", Justification = "Numeric literals are independent canonical boundary and overflow test vectors.")]
public sealed partial class FontFamilyMapTests
{
    /// <summary>The canonical all-code-points representation.</summary>
    private const string DefaultUnicode = "0000-10ffff";

    /// <summary>The canonical single character representation used in state checks.</summary>
    private const string SingleUnicode = "0041-0041";

    /// <summary>The stored range used to verify failed assignments are transactional.</summary>
    private const string PreservedUnicode = "0020-002f,0010-001f";

    /// <summary>The parameter name used by the Unicode setter.</summary>
    private const string ValueParameter = "value";

    /// <summary>The internal simple-map property name.</summary>
    private const string SimpleProperty = "IsSimpleFamilyMap";

    /// <summary>The internal range-array property name.</summary>
    private const string RangesProperty = "Ranges";

    /// <summary>The internal membership method name.</summary>
    private const string InRangeMethod = "InRange";

    /// <summary>The internal endpoint property names.</summary>
    private const string FirstProperty = "First";

    /// <summary>The internal final endpoint property name.</summary>
    private const string LastProperty = "Last";

    /// <summary>The internal unsigned difference property name.</summary>
    private const string DeltaProperty = "Delta";

    /// <summary>Direct construction, derivation, mutations and reference identity need no owner or native stack.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicConstructionStorageAndInstanceIsolation()
    {
        var first = new FontFamilyMap();
        var second = new FontFamilyMap();
        var derived = new DerivedMap();
        await Assert.That(first.Unicode).IsEqualTo(DefaultUnicode);
        await Assert.That(first.Target is null).IsTrue();
        await Assert.That(first.Language is null).IsTrue();
        await Assert.That(first.Scale).IsEqualTo(1D);
        await Assert.That(derived.ReadDefault()).IsEqualTo(DefaultUnicode);
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.Equals(first)).IsTrue();
        await Assert.That(EqualsNull(first)).IsFalse();
        await Assert.That(first.ToString()).IsEqualTo(typeof(FontFamilyMap).FullName);
        var hash = first.GetHashCode();
        var language = XmlLanguage.GetLanguage("en-US");
        var target = new string(" arbitrary, non-font # name ".ToCharArray());
        first.Unicode = "41";
        first.Target = target;
        first.Scale = 2;
        first.Language = language;
        await Assert.That(first.Unicode).IsEqualTo(SingleUnicode);
        await Assert.That(ReferenceEquals(first.Target, target)).IsTrue();
        await Assert.That(ReferenceEquals(first.Language, language)).IsTrue();
        await Assert.That(first.Scale).IsEqualTo(2D);
        await Assert.That(first.GetHashCode()).IsEqualTo(hash);
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(second.Unicode).IsEqualTo(DefaultUnicode);
        await Assert.That(second.Target is null).IsTrue();
        await Assert.That(second.Language is null).IsTrue();
        await Assert.That(second.Scale).IsEqualTo(1D);
        first.Language = XmlLanguage.Empty;
        await Assert.That(ReferenceEquals(first.Language, XmlLanguage.Empty)).IsTrue();
        first.Language = null!;
        await Assert.That(first.Language is null).IsTrue();
        foreach (var text in new[] { string.Empty, " ", "\t\r\n", target, null })
        {
            first.Target = text!;
            await Assert.That(ReferenceEquals(first.Target, text)).IsTrue();
            await Assert.That(first.Unicode).IsEqualTo(SingleUnicode);
            await Assert.That(first.Scale).IsEqualTo(2D);
            await Assert.That(first.Language is null).IsTrue();
        }
    }

    /// <summary>Accepted inputs preserve order, duplicates, surrogates, wrapping and trailing commas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodeAcceptsCanonicalGrammarAndSignedOverflow()
    {
        (string Input, string Output)[] cases =
        [
            (string.Empty, string.Empty),
            ("0", "0000-0000"),
            ("9", "0009-0009"),
            ("a", "000a-000a"),
            ("F", "000f-000f"),
            (" A - f ", "000a-000f"),
            ("0,10FFFF,D800-DFFF", "0000-0000,10ffff-10ffff,d800-dfff"),
            ("20-2f,10-1f,20-2f", $"{PreservedUnicode},0020-002f"),
            ("a?", "00a0-00af"),
            ("0?????", "0000-fffff"),
            ("10????", "100000-10ffff"),
            (" A ?", "00a0-00af"),
            ("A,", "000a-000a"),
            ("A ,B", "000a-000a,000b-000b"),
            (" 0 - 9 , A - F ", "0000-0009,000a-000f"),
            ("1?,2?", "0010-001f,0020-002f"),
            ("100000000", "0000-0000"),
            ("00000000000000000000000000001", "0001-0001"),
            ("FFFFFFFF", "ffffffff-ffffffff"),
            ("80000000", "80000000-80000000"),
            ("FFFFFFFF-0", "ffffffff-0000"),
            ("80000000-10FFFF", "80000000-10ffff"),
            ("FFFFFFFF?", "fffffff0-ffffffff"),
            ("100000000?", "0000-000f"),
            ("FFFFFFF0-FFFFFFFF", "fffffff0-ffffffff"),
            ("10ffff,", "10ffff-10ffff")
        ];
        var map = new FontFamilyMap();
        foreach (var item in cases)
        {
            map.Unicode = item.Input;
            await Assert.That(map.Unicode).IsEqualTo(item.Output);
            await Assert.That(map.Unicode).IsEqualTo(item.Output);

            // Every emitted representation must itself be accepted without information loss.
            var roundTrip = new FontFamilyMap { Unicode = item.Output };
            await Assert.That(roundTrip.Unicode).IsEqualTo(item.Output);
        }
    }

    /// <summary>Invalid input cannot partially commit ranges or alter another property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodeFailuresAreTransactionalAndAsciiSpaceOnly()
    {
        var language = XmlLanguage.GetLanguage("fr");
        var map = new FontFamilyMap
        {
            Unicode = PreservedUnicode,
            Target = "saved family",
            Scale = 3,
            Language = language
        };
        string[] invalid =
        [
            " ", ",", "A,,B", "A, ", "-1", "+1", "0xA", "U+0041", "G", "?", "1-",
            "2-1", "110000", "0-110000", "11????", "0??????", "0???????", "A? ",
            "A?B", "A?-B", "A\t", "A\n", "A\r", "\tA", "\nA", "\u00a0", "A\u00a0",
            "\uff11", "/", ":", "@", "`", "g", "z", "[", "{", "1-?", "1- G", "1--2",
            "0-FFFFFFFF", "FFFFFFFF-80000000", "80000000-7FFFFFFF", "A,1-", "A,110000",
            "A,2-1", "A,G", "1? ,2", "1?, ", "1?\t", "1,?", "1;2", "A- F ?"
        ];
        foreach (var input in invalid)
        {
            var error = Capture(() => map.Unicode = input);
            await Assert.That(error is FormatException { InnerException: null }).IsTrue();
            await Assert.That(map.Unicode).IsEqualTo(PreservedUnicode);
            await Assert.That(map.Target).IsEqualTo("saved family");
            await Assert.That(map.Scale).IsEqualTo(3D);
            await Assert.That(ReferenceEquals(map.Language, language)).IsTrue();
        }

        var nullError = Capture(() => map.Unicode = null!);
        await Assert.That(nullError is ArgumentNullException { ParamName: ValueParameter }).IsTrue();
        await Assert.That(map.Unicode).IsEqualTo(PreservedUnicode);
    }

    /// <summary>A separately generated valid corpus checks invariant formatting and input order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Security", "CA5394", Justification = "The fixed seed generates reproducible parser test vectors, not security-sensitive randomness.")]
    public async Task GeneratedRangesAreInvariantAcrossCultures()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            var random = new Random(2766);
            for (var iteration = 0; iteration < 128; ++iteration)
            {
                var first = random.Next(0x110000);
                var last = random.Next(first, 0x110000);
                var input = $"{first.ToString("X", CultureInfo.InvariantCulture)} - {last.ToString("X", CultureInfo.InvariantCulture)}";
                var expected = $"{first.ToString("x4", CultureInfo.InvariantCulture)}-{last.ToString("x4", CultureInfo.InvariantCulture)}";
                var map = new FontFamilyMap { Unicode = $"{input},{input}," };
                await Assert.That(map.Unicode).IsEqualTo($"{expected},{expected}");
                await Assert.That(Capture(() => map.Unicode = $"{input};") is FormatException).IsTrue();
                await Assert.That(map.Unicode).IsEqualTo($"{expected},{expected}");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>NaN and nonpositive values fail before storage, while larger positive values clamp.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScaleBoundaryValidationAndClamping()
    {
        var language = XmlLanguage.GetLanguage("ja");
        var map = new FontFamilyMap { Unicode = SingleUnicode, Target = "scale family", Language = language };
        foreach (var value in new[] { double.Epsilon, 1D, 2D, double.BitDecrement(100D), 100D })
        {
            map.Scale = value;
            await Assert.That(map.Scale).IsEqualTo(value);
        }

        foreach (var value in new[] { double.BitIncrement(100D), double.MaxValue, double.PositiveInfinity })
        {
            map.Scale = value;
            await Assert.That(map.Scale).IsEqualTo(100D);
        }

        foreach (var value in new[] { double.NaN, 0D, -0D, -double.Epsilon, -1D, double.MinValue, double.NegativeInfinity })
        {
            map.Scale = 2;
            var error = Capture(() => map.Scale = value);
            await Assert.That(error is ArgumentException { ParamName: null, InnerException: null }).IsTrue();
            await Assert.That(error!.GetType()).IsEqualTo(typeof(ArgumentException));
            await Assert.That(map.Scale).IsEqualTo(2D);
            await Assert.That(map.Unicode).IsEqualTo(SingleUnicode);
            await Assert.That(map.Target).IsEqualTo("scale family");
            await Assert.That(ReferenceEquals(map.Language, language)).IsTrue();
        }
    }

    /// <summary>Retained internals preserve shared defaults, inclusive bounds and signed interval arithmetic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalInternalRangeStorageAndSimpleMapIdentity()
    {
        var map = new FontFamilyMap();
        var peer = new FontFamilyMap();
        var internalDefault = (FontFamilyMap)typeof(FontFamilyMap).GetField("Default", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        await Assert.That(Simple(map)).IsTrue();
        await Assert.That(ReferenceEquals(ReadRanges(map), ReadRanges(peer))).IsTrue();
        await Assert.That(ReferenceEquals(ReadRanges(map), ReadRanges(internalDefault))).IsTrue();
        await Assert.That(Contains(map, 0)).IsTrue();
        await Assert.That(Contains(map, 0x10FFFF)).IsTrue();
        await Assert.That(Contains(map, -1)).IsFalse();
        await Assert.That(Contains(map, 0x110000)).IsFalse();
        map.Target = "any target";
        await Assert.That(Simple(map)).IsTrue();
        map.Language = XmlLanguage.Empty;
        await Assert.That(Simple(map)).IsFalse();
        map.Language = null!;
        map.Scale = 2;
        await Assert.That(Simple(map)).IsFalse();
        map.Scale = 1;
        await Assert.That(Simple(map)).IsTrue();
        map.Unicode = DefaultUnicode;
        await Assert.That(Simple(map)).IsFalse();
        await Assert.That(ReferenceEquals(ReadRanges(map), ReadRanges(peer))).IsFalse();
        map.Unicode = "10-1f,41-42";
        foreach (var code in new[] { 0x10, 0x1F, 0x41, 0x42 })
        {
            await Assert.That(Contains(map, code)).IsTrue();
        }

        foreach (var code in new[] { 0x0F, 0x20, 0x40, 0x43, int.MinValue, int.MaxValue })
        {
            await Assert.That(Contains(map, code)).IsFalse();
        }

        await AssertRange(ReadRanges(map).GetValue(0)!, 0x10, 0x1F, 0x0F);
        map.Unicode = "80000000-10FFFF";
        await AssertRange(ReadRanges(map).GetValue(0)!, int.MinValue, 0x10FFFF, 0x8010FFFFU);
        await Assert.That(Contains(map, int.MinValue)).IsTrue();
        await Assert.That(Contains(map, -1)).IsTrue();
        await Assert.That(Contains(map, 0)).IsTrue();
        await Assert.That(Contains(map, 0x10FFFF)).IsTrue();
        await Assert.That(Contains(map, 0x110000)).IsFalse();
        map.Unicode = string.Empty;
        await Assert.That(ReadRanges(map).Length).IsEqualTo(0);
        await Assert.That(Contains(map, 0)).IsFalse();

        var constructor = typeof(FontFamilyMap).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(int), typeof(int), typeof(XmlLanguage), typeof(string), typeof(double)],
            null)!;
        var language = XmlLanguage.GetLanguage("de");
        var custom = (FontFamilyMap)constructor.Invoke([1, 2, language, "internal target", 3D]);
        await Assert.That(custom.Unicode).IsEqualTo("0001-0002");
        await Assert.That(ReferenceEquals(custom.Language, language)).IsTrue();
        await Assert.That(custom.Target).IsEqualTo("internal target");
        await Assert.That(custom.Scale).IsEqualTo(3D);
        var zeroFirst = (FontFamilyMap)constructor.Invoke([0, 2, null, null, 1D]);
        await Assert.That(zeroFirst.Unicode).IsEqualTo("0000-0002");
        await Assert.That(Simple(zeroFirst)).IsFalse();
    }

    /// <summary>Checks the source expected public shape pending the root's genuine raw metadata comparison.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "SST1442", Justification = "The branches check the complete public metadata shape and each property-specific attribute contract together.")]
    public async Task PublicMetadataMatchesSourceExpectedShape()
    {
        var type = typeof(FontFamilyMap);
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        await Assert.That(type.IsPublic && !type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That((type.Attributes & TypeAttributes.BeforeFieldInit) != 0).IsTrue();
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetConstructors(Flags).Length).IsEqualTo(1);
        await Assert.That(type.GetConstructors(Flags)[0].GetParameters().Length).IsEqualTo(0);
        var constructor = type.GetConstructors(Flags)[0];
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetProperties(Flags).Length).IsEqualTo(4);
        await Assert.That(type.GetMethods(Flags).Length).IsEqualTo(8);
        var nullability = new NullabilityInfoContext();
        foreach (var name in new[] { nameof(FontFamilyMap.Unicode), nameof(FontFamilyMap.Target), nameof(FontFamilyMap.Language), nameof(FontFamilyMap.Scale) })
        {
            var property = type.GetProperty(name)!;
            await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
            var getter = property.GetMethod!;
            var setter = property.SetMethod!;
            await Assert.That(getter.IsPublic && getter.IsSpecialName && getter.IsHideBySig && !getter.IsVirtual).IsTrue();
            await Assert.That(setter.IsPublic && setter.IsSpecialName && setter.IsHideBySig && !setter.IsVirtual).IsTrue();
            await Assert.That(setter.GetParameters()[0].Name).IsEqualTo(ValueParameter);
            await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(setter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(setter.GetParameters()[0].Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(setter.GetParameters()[0].GetCustomAttributesData().Count).IsEqualTo(0);
            if (property.PropertyType != typeof(double))
            {
                await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(nullability.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
            }

            var attribute = property.GetCustomAttribute<DesignerSerializationOptionsAttribute>();
            if (name == nameof(FontFamilyMap.Unicode) || name == nameof(FontFamilyMap.Target))
            {
                await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(1);
                await Assert.That(attribute!.DesignerSerializationOptions).IsEqualTo(DesignerSerializationOptions.SerializeAsAttribute);
                await Assert.That(attribute!.GetType().Assembly.GetName().Name).IsEqualTo("WindowsBase");
            }
            else
            {
                await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
                await Assert.That(attribute is null).IsTrue();
            }
        }
    }

    /// <summary>Checks null equality without propagating the BCL receiver nullability annotation to the caller.</summary>
    /// <param name="map">The non-null map whose inherited equality contract is tested.</param>
    /// <returns>Whether the map equals null.</returns>
    [SuppressMessage("Maintainability", "CA1508", Justification = "The inherited equality result for null is an explicit regression assertion.")]
    private static bool EqualsNull(FontFamilyMap map) => map.Equals(null);

    /// <summary>Reads the retained simple-map property without widening the public surface.</summary>
    /// <param name="map">The map to inspect.</param>
    /// <returns>The internal simple-map result.</returns>
    private static bool Simple(FontFamilyMap map) => (bool)typeof(FontFamilyMap).GetProperty(SimpleProperty, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(map)!;

    /// <summary>Reads the retained internal range array.</summary>
    /// <param name="map">The map to inspect.</param>
    /// <returns>The actual stored range array.</returns>
    private static Array ReadRanges(FontFamilyMap map) => (Array)typeof(FontFamilyMap).GetProperty(RangesProperty, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(map)!;

    /// <summary>Invokes retained internal membership without public test hooks.</summary>
    /// <param name="map">The map to query.</param>
    /// <param name="code">The character code.</param>
    /// <returns>The canonical membership result.</returns>
    private static bool Contains(
        FontFamilyMap map,
        int code) => (bool)typeof(FontFamilyMap).GetMethod(InRangeMethod, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(map, [code])!;

    /// <summary>Checks stored endpoints and the independently specified unsigned difference.</summary>
    /// <param name="range">The internal range instance.</param>
    /// <param name="first">The expected first endpoint.</param>
    /// <param name="last">The expected final endpoint.</param>
    /// <param name="delta">The expected unsigned difference.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRange(
        object range,
        int first,
        int last,
        uint delta)
    {
        var type = range.GetType();
        await Assert.That((int)type.GetProperty(FirstProperty, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!).IsEqualTo(first);
        await Assert.That((int)type.GetProperty(LastProperty, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!).IsEqualTo(last);
        await Assert.That((uint)type.GetProperty(DeltaProperty, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!).IsEqualTo(delta);
    }

    /// <summary>Captures failure type, diagnostic and state without asserting product implementation details.</summary>
    /// <param name="action">The public operation.</param>
    /// <returns>The thrown exception, or null.</returns>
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

    /// <summary>Demonstrates ordinary public inheritance and construction.</summary>
    private sealed class DerivedMap : FontFamilyMap
    {
        /// <summary>Reads the inherited public Unicode property.</summary>
        /// <returns>The current range text.</returns>
        internal string ReadDefault() => Unicode;
    }
}
