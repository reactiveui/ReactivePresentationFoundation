// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the custom property data of strokes, drawing attributes and collections survives a save and a load for every supported type, and how the data is validated.</summary>
public sealed class InkSerializedFormatPropertyTests
{
    /// <summary>The number of elements of the large arrays.</summary>
    private const int LargeArray = 3000;

    /// <summary>The step between the points of the strokes in HIMETRIC units.</summary>
    private const int Step = 17;

    /// <summary>The size of the first integer that the data uses.</summary>
    private const int Negative = -5;

    /// <summary>A short value.</summary>
    private const short ShortValue = -2;

    /// <summary>An unsigned short value.</summary>
    private const ushort UShortValue = 65_000;

    /// <summary>An unsigned integer value.</summary>
    private const uint UIntValue = 4_000_000_000;

    /// <summary>A long value.</summary>
    private const long LongValue = -9_000_000_000_000;

    /// <summary>An unsigned long value.</summary>
    private const ulong ULongValue = 18_000_000_000_000_000_000;

    /// <summary>A single precision value.</summary>
    private const float SingleValue = 1.5F;

    /// <summary>A double precision value.</summary>
    private const double DoubleValue = -2.25;

    /// <summary>A byte value.</summary>
    private const byte ByteValue = 7;

    /// <summary>The year of the dates that the data uses.</summary>
    private const int Year = 2020;

    /// <summary>The month of the dates that the data uses.</summary>
    private const int Month = 2;

    /// <summary>The day of the dates that the data uses.</summary>
    private const int Day = 3;

    /// <summary>The hour of the dates that the data uses.</summary>
    private const int Hour = 4;

    /// <summary>The minute and second of the dates that the data uses.</summary>
    private const int MinuteAndSecond = 5;

    /// <summary>The index of the third property of the order check.</summary>
    private const int ThirdIndex = 2;

    /// <summary>A lone surrogate, which cannot be stored as UTF-8 text.</summary>
    private const char LoneSurrogate = '\uD800';

    /// <summary>The first identifier of the properties of the tests.</summary>
    private static readonly Guid FirstId = new("10000000-0000-0000-0000-000000000001");

    /// <summary>The identifier of a property that the original format stores as bytes without a type.</summary>
    private static readonly Guid TabletInternalId = new("9b6267b8-3968-4048-ab74-f490406a2dfa");

    /// <summary>The identifier of the color of the drawing attributes.</summary>
    private static readonly Guid ColorId = new("5329cda5-fa5b-4ed2-bb32-834601724428");

    /// <summary>The identifier of the stylus tip of the drawing attributes.</summary>
    private static readonly Guid StylusTipId = new("3526c731-ee79-4988-b93e-70d92f8907ed");

    /// <summary>The identifier of the stylus tip transform of the drawing attributes.</summary>
    private static readonly Guid StylusTipTransformId = new("4b63bc16-7bc4-4fd2-95da-acff4775732d");

    /// <summary>The date that the data uses.</summary>
    private static readonly DateTime SampleDate = new(Year, Month, Day, Hour, MinuteAndSecond, MinuteAndSecond, DateTimeKind.Unspecified);

    /// <summary>Three bytes that the original format stores without type information.</summary>
    private static readonly byte[] ThreeBytes = [1, 2, 3];

    /// <summary>Three integers that the clone check uses.</summary>
    private static readonly int[] ThreeIntegers = [1, 2, 3];

    /// <summary>An array of characters that cannot be stored.</summary>
    private static readonly char[] LoneSurrogates = [LoneSurrogate];

    /// <summary>The compression choices of the round trips.</summary>
    private static readonly bool[] CompressChoices = [true, false];

    /// <summary>The values of every supported type, which the property tests use.</summary>
    private static readonly object[] SupportedValues =
    [
        'x', 'é', ByteValue, ShortValue, UShortValue, Negative, UIntValue, LongValue, ULongValue, SingleValue, DoubleValue, SampleDate, true, false,
        "héllo wörld", string.Empty, 123.456M,
        new char[] { 'a', 'é', 'z' }, new byte[] { 1, 2, 3 }, new short[] { ShortValue, 1 }, new ushort[] { UShortValue, 1 }, new int[] { Negative, 1 }, new uint[] { UIntValue, 1 },
        new long[] { LongValue, 1 }, new ulong[] { ULongValue, 1 }, new float[] { SingleValue, -1 }, new double[] { DoubleValue, 1 }, new[] { SampleDate, SampleDate.AddDays(1) },
        new[] { true, false, true }, new[] { 1.5M, -2.5M }, Array.Empty<int>(), Array.Empty<byte>(), LargeIntegers(), LargeBytes(),
    ];

    /// <summary>Property data of every supported type survives a round trip on a stroke, on drawing attributes and on a collection.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EverySupportedTypeSurvivesARoundTrip(bool compress)
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        var strokes = new StrokeCollection { stroke };
        var values = SupportedValues;
        for (var index = 0; index < values.Length; index++)
        {
            var id = IdOf(index);
            stroke.AddPropertyData(id, values[index]);
            stroke.DrawingAttributes.AddPropertyData(id, values[index]);
            strokes.AddPropertyData(id, values[index]);
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        for (var index = 0; index < values.Length; index++)
        {
            var id = IdOf(index);
            await Assert.That(Text(loaded.GetPropertyData(id))).IsEqualTo(Text(values[index]));
            await Assert.That(Text(loaded[0].GetPropertyData(id))).IsEqualTo(Text(values[index]));
            await Assert.That(Text(loaded[0].DrawingAttributes.GetPropertyData(id))).IsEqualTo(Text(values[index]));
            await Assert.That(loaded.GetPropertyData(id).GetType()).IsEqualTo(values[index].GetType());
        }

        await Assert.That(loaded.GetPropertyDataIds().Length).IsEqualTo(values.Length);
        await Assert.That(loaded[0].GetPropertyDataIds().Length).IsEqualTo(values.Length);
    }

    /// <summary>The order of the property data of a stroke is kept.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task PropertyDataKeepsItsOrder(bool compress)
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        Guid[] ids = [IdOf(ThirdIndex), IdOf(0), IdOf(1)];
        foreach (var id in ids)
        {
            stroke.AddPropertyData(id, id.ToString());
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, compress);
        await Assert.That(string.Join(',', loaded[0].GetPropertyDataIds())).IsEqualTo(string.Join(',', ids));
    }

    /// <summary>Property data that the original format stores as bytes without type information is only accepted as bytes, and survives.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OriginalFormatPropertiesAreBytes()
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        await Assert.That(() => stroke.AddPropertyData(TabletInternalId, "text")).Throws<ArgumentException>();
        stroke.AddPropertyData(TabletInternalId, ThreeBytes);
        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, true);
        await Assert.That(Text(loaded[0].GetPropertyData(TabletInternalId))).IsEqualTo("1,2,3");
    }

    /// <summary>Types that the format cannot store, empty identifiers, missing data and characters or dates that cannot be written are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedDataIsRejected()
    {
        var strokes = new StrokeCollection();
        await Assert.That(() => strokes.AddPropertyData(FirstId, new())).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, new Uri("http://localhost/"))).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, default(Point))).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, new List<int>())).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(Guid.Empty, 1)).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, LoneSurrogate)).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, LoneSurrogates)).Throws<ArgumentException>();
        await Assert.That(() => strokes.AddPropertyData(FirstId, DateTime.MinValue.AddDays(1))).Throws<ArgumentException>();
        await Assert.That(strokes.GetPropertyDataIds().Length).IsEqualTo(0);
    }

    /// <summary>The identifiers of the drawing attributes only take values of their own types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingAttributeIdentifiersAreTyped()
    {
        var attributes = new DrawingAttributes();
        await Assert.That(() => attributes.AddPropertyData(ColorId, "red")).Throws<ArgumentException>();
        await Assert.That(() => attributes.AddPropertyData(StylusTipId, "square")).Throws<ArgumentException>();
        await Assert.That(() => attributes.AddPropertyData(StylusTipId, Negative)).Throws<ArgumentException>();
        await Assert.That(() => attributes.AddPropertyData(StylusTipTransformId, 1)).Throws<ArgumentException>();
    }

    /// <summary>Property data of a stroke that is added again replaces the old value, and the new value is the one that is saved.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ReplacedPropertyDataIsTheOneThatIsSaved(bool compress)
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        stroke.AddPropertyData(FirstId, "first");
        stroke.AddPropertyData(FirstId, "second");
        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, compress);
        await Assert.That(loaded[0].GetPropertyData(FirstId)).IsEqualTo("second");
        await Assert.That(CompressChoices.Length).IsEqualTo(CompressChoices.Length);
    }

    /// <summary>Property data of collections and strokes is copied by clones, and arrays are copied with their elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonesCopyArrays()
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        var array = (int[])ThreeIntegers.Clone();
        stroke.AddPropertyData(FirstId, array);
        var clone = stroke.Clone();
        array[0] = Negative;
        await Assert.That(Text(clone.GetPropertyData(FirstId))).IsEqualTo("1,2,3");
        await Assert.That(ReferenceEquals(clone.GetPropertyData(FirstId), array)).IsFalse();
    }

    /// <summary>Gets the identifier of the property with an index.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The identifier.</returns>
    private static Guid IdOf(int index)
    {
        var bytes = FirstId.ToByteArray();
        bytes[0] = (byte)(index + 1);
        return new(bytes);
    }

    /// <summary>Gets a large array of integers that is packed into fewer bytes.</summary>
    /// <returns>The array.</returns>
    private static int[] LargeIntegers()
    {
        var values = new int[LargeArray];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = (index * Step) % Hour;
        }

        return values;
    }

    /// <summary>Gets a large array of bytes.</summary>
    /// <returns>The array.</returns>
    private static byte[] LargeBytes()
    {
        var values = new byte[LargeArray];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = (byte)(index % Step);
        }

        return values;
    }

    /// <summary>Gets a value as text, with the elements of arrays.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string Text(object value)
    {
        if (value is not Array array)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture)!;
        }

        var items = new string[array.Length];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = Convert.ToString(array.GetValue(index), CultureInfo.InvariantCulture)!;
        }

        return string.Join(',', items);
    }
}
