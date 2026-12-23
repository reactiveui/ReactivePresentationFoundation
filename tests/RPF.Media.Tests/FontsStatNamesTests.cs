// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks that the instances of a variable font that have no subfamily name are named from the axis values of its <c>STAT</c> table.</summary>
[NotInParallel]
public sealed class FontsStatNamesTests
{
    /// <summary>Number of upright and oblique styles for each physical face.</summary>
    private const int StyleCount = 2;

    /// <summary>The name of the family of the variable font.</summary>
    private const string Family = "Rpf Stat";

    /// <summary>The name identifier of the weight axis name.</summary>
    private const int WeightAxisName = 300;

    /// <summary>The name identifier of the width axis name.</summary>
    private const int WidthAxisName = 301;

    /// <summary>The name identifier of the name Light.</summary>
    private const int LightName = 410;

    /// <summary>The name identifier of the name Regular.</summary>
    private const int RegularName = 411;

    /// <summary>The name identifier of the name Semibold.</summary>
    private const int SemiboldName = 412;

    /// <summary>The name identifier of the name Heavy.</summary>
    private const int HeavyName = 413;

    /// <summary>The name identifier of the name Condensed.</summary>
    private const int CondensedName = 414;

    /// <summary>The name identifier of the name Display, which a multi-axis value gives.</summary>
    private const int DisplayName = 415;

    /// <summary>The flags of an axis value whose name is left out of composed names.</summary>
    private const ushort Elidable = 2;

    /// <summary>The 16.16 fixed-point scale.</summary>
    private const double Fixed = 65536.0;

    /// <summary>The OpenType weight of the Light instance.</summary>
    private const int LightWeight = 300;

    /// <summary>The OpenType weight of the Regular instance.</summary>
    private const int RegularWeight = 400;

    /// <summary>The weight inside the range of the Semibold name.</summary>
    private const int SemiboldWeight = 650;

    /// <summary>The OpenType weight of the Heavy instance.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The weight below the lowest range.</summary>
    private const int UnnamedWeight = 100;

    /// <summary>The first weight of the Semibold range.</summary>
    private const double SemiboldFrom = 600;

    /// <summary>The last weight of the Semibold range.</summary>
    private const double SemiboldTo = 700;

    /// <summary>The weight of the linked value of Heavy.</summary>
    private const double HeavyLinked = 700;

    /// <summary>The width percentage of the Condensed value.</summary>
    private const double CondensedWidth = 75;

    /// <summary>The percentage of normal width.</summary>
    private const double NormalWidth = 100;

    /// <summary>The name identifier of the subfamily name.</summary>
    private const int SubfamilyNameId = 2;

    /// <summary>The name identifier of the full name.</summary>
    private const int FullNameId = 4;

    /// <summary>The name identifier of the PostScript name.</summary>
    private const int PostScriptNameId = 6;

    /// <summary>The number of named instances of the font.</summary>
    private const int InstanceCount = 4;

    /// <summary>The face name of the regular instance.</summary>
    private const string RegularText = "Regular";

    /// <summary>The lowest weight of the weight axis.</summary>
    private const double MinimumWeight = 100.0;

    /// <summary>The format of an axis value that names one value.</summary>
    private const int FormatSingle = 1;

    /// <summary>The format of an axis value that names a range.</summary>
    private const int FormatRange = 2;

    /// <summary>The format of an axis value that has a linked value.</summary>
    private const int FormatLinked = 3;

    /// <summary>The format of an axis value that names several axes.</summary>
    private const int FormatMulti = 4;

    /// <summary>The minor version of the table.</summary>
    private const int StatMinor = 2;

    /// <summary>The size of the header of the table.</summary>
    private const int HeaderSize = 20;

    /// <summary>The divisor that cuts a table in half.</summary>
    private const int Half = 2;

    /// <summary>The user coordinates of the location CondensedLightLocation.</summary>
    private static readonly double[] CondensedLightLocation = [LightWeight, CondensedWidth];

    /// <summary>The user coordinates of the location NormalHeavyLocation.</summary>
    private static readonly double[] NormalHeavyLocation = [HeavyWeight, NormalWidth];

    /// <summary>The user coordinates of the location NormalRegularLocation.</summary>
    private static readonly double[] NormalRegularLocation = [RegularWeight, NormalWidth];

    /// <summary>The user coordinates of the location UnnamedLocation.</summary>
    private static readonly double[] UnnamedLocation = [UnnamedWeight, NormalWidth];

    /// <summary>The user coordinates of the location HeavyCondensedLocation.</summary>
    private static readonly double[] HeavyCondensedLocation = [HeavyWeight, CondensedWidth];

    /// <summary>The user coordinates of the location NormalLightLocation.</summary>
    private static readonly double[] NormalLightLocation = [LightWeight, NormalWidth];

    /// <summary>The name identifiers the tests expect: LightCondensedIds.</summary>
    private static readonly ushort[] LightCondensedIds = [LightName, CondensedName];

    /// <summary>The name identifiers the tests expect: HeavyIds.</summary>
    private static readonly ushort[] HeavyIds = [HeavyName];

    /// <summary>The name identifiers the tests expect: RegularIds.</summary>
    private static readonly ushort[] RegularIds = [RegularName];

    /// <summary>The name identifiers the tests expect: DisplayIds.</summary>
    private static readonly ushort[] DisplayIds = [DisplayName];

    /// <summary>The instances without a subfamily name are named by the matching axis values: a value, a range and a linked value; the elidable name falls back to the elided fallback name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InstancesWithoutNamesUseTheStatTable()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.Write("stat.ttf", CreateFont());
        SystemFontCatalog.UseDirectories([scope.Folder]);

        var names = new List<string>();
        foreach (var typeface in new FontFamily(Family).GetTypefaces())
        {
            names.Add(GetFirst(typeface.FaceNames));
        }

        await Assert.That(names.Count).IsEqualTo(InstanceCount * StyleCount);
        await Assert.That(names).Contains("Light");
        await Assert.That(names).Contains(RegularText);
        await Assert.That(names).Contains("Semibold");
        await Assert.That(names).Contains("Heavy");
    }

    /// <summary>Several axis values of different axes are ordered by the ordering of their axes, and an elidable one is left out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamesAreOrderedByAxisAndElidableNamesAreLeftOut()
    {
        var variations = CreateTwoAxes();
        var stat = CreateTwoAxisStat();

        var condensedLight = OpenTypeStatNames.ComposeNameIds(stat, variations, CondensedLightLocation);
        var normalHeavy = OpenTypeStatNames.ComposeNameIds(stat, variations, NormalHeavyLocation);
        var normalRegular = OpenTypeStatNames.ComposeNameIds(stat, variations, NormalRegularLocation);
        var unnamed = OpenTypeStatNames.ComposeNameIds(stat, variations, UnnamedLocation);

        await Assert.That(condensedLight).IsEquivalentTo(LightCondensedIds);
        await Assert.That(normalHeavy).IsEquivalentTo(HeavyIds);
        await Assert.That(normalRegular).IsEquivalentTo(RegularIds);
        await Assert.That(unnamed).IsEquivalentTo(RegularIds);
    }

    /// <summary>A multi-axis value names a location on several axes at once and replaces the values of its axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiAxisValueReplacesTheValuesOfItsAxes()
    {
        var variations = CreateTwoAxes();
        var stat = CreateTwoAxisStat();

        var ids = OpenTypeStatNames.ComposeNameIds(stat, variations, HeavyCondensedLocation);

        await Assert.That(ids).IsEquivalentTo(DisplayIds);
    }

    /// <summary>A table that is cut off names nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedTableNamesNothing()
    {
        var variations = CreateTwoAxes();
        var stat = CreateTwoAxisStat();

        await Assert.That(OpenTypeStatNames.ComposeNameIds(stat.AsSpan(0, HeaderSize / Half), variations, NormalLightLocation)).IsEmpty();
        await Assert.That(OpenTypeStatNames.ComposeNameIds([], variations, NormalLightLocation)).IsEmpty();
    }

    /// <summary>Gets the first text of a localized dictionary.</summary>
    /// <param name="names">The names.</param>
    /// <returns>The first name.</returns>
    private static string GetFirst(LanguageSpecificStringDictionary names)
    {
        using var enumerator = names.GetEnumerator();
        return enumerator.MoveNext() ? enumerator.Current.Value : string.Empty;
    }

    /// <summary>Creates the variable font of the fixture with instances that have no subfamily names and a <c>STAT</c> table.</summary>
    /// <returns>The font.</returns>
    private static byte[] CreateFont()
    {
        var font = VariableFontFixture.Create(Family);
        var axes = new[] { (SyntheticVariations.WeightAxis, MinimumWeight, (double)RegularWeight, (double)HeavyWeight, WeightAxisName) };
        var instances = new (int NameId, double[] Coordinates)[]
        {
            (ushort.MaxValue, [LightWeight]),
            (ushort.MaxValue, [RegularWeight]),
            (ushort.MaxValue, [SemiboldWeight]),
            (ushort.MaxValue, [HeavyWeight]),
        };
        font = SyntheticSfnt.WithTable(font, SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances));
        font = SyntheticSfnt.WithTable(font, SyntheticVariations.NameTag, SyntheticVariations.Name(
            (1, Family),
            (SubfamilyNameId, RegularText),
            (FullNameId, $"{Family} {RegularText}"),
            (PostScriptNameId, "RpfStat"),
            (WeightAxisName, "Weight"),
            (LightName, "Light"),
            (RegularName, RegularText),
            (SemiboldName, "Semibold"),
            (HeavyName, "Heavy")));
        var stat = CreateStat(
            RegularName,
            [(SyntheticVariations.WeightAxis, WeightAxisName, 0)],
            [
                Single(0, 0, LightName, LightWeight),
                Single(0, Elidable, RegularName, RegularWeight),
                Range(0, 0, SemiboldName, SemiboldWeight, SemiboldFrom, SemiboldTo),
                Linked(0, 0, HeavyName, HeavyWeight, HeavyLinked),
            ]);
        return SyntheticSfnt.WithTable(font, OpenTypeStatNames.StatTag, stat);
    }

    /// <summary>Creates the axes of a font with a weight and a width axis.</summary>
    /// <returns>The axes.</returns>
    private static OpenTypeFontVariations CreateTwoAxes()
    {
        var axes = new[]
        {
            (SyntheticVariations.WeightAxis, MinimumWeight, (double)RegularWeight, (double)HeavyWeight, WeightAxisName),
            (SyntheticVariations.WidthAxis, CondensedWidth, NormalWidth, NormalWidth, WidthAxisName),
        };
        var fvar = SyntheticVariations.Fvar(axes, [(ushort.MaxValue, [RegularWeight, NormalWidth])]);
        return OpenTypeFontVariations.TryRead(fvar, default)!;
    }

    /// <summary>Creates a <c>STAT</c> table for a weight and a width axis, with a multi-axis value for heavy condensed text.</summary>
    /// <returns>The table.</returns>
    private static byte[] CreateTwoAxisStat() => CreateStat(
        RegularName,
        [(SyntheticVariations.WeightAxis, WeightAxisName, 0), (SyntheticVariations.WidthAxis, WidthAxisName, 1)],
        [
            Single(0, 0, LightName, LightWeight),
            Single(0, Elidable, RegularName, RegularWeight),
            Single(0, 0, HeavyName, HeavyWeight),
            Single(1, 0, CondensedName, CondensedWidth),
            Single(1, Elidable, RegularName, NormalWidth),
            Multi(DisplayName, (0, HeavyWeight), (1, CondensedWidth)),
        ]);

    /// <summary>Creates a <c>STAT</c> table of version 1.2.</summary>
    /// <param name="fallback">The name identifier of the elided fallback name.</param>
    /// <param name="axes">The design axes: tag, name identifier and ordering.</param>
    /// <param name="values">The axis value tables.</param>
    /// <returns>The table.</returns>
    private static byte[] CreateStat(int fallback, (uint Tag, int NameId, int Ordering)[] axes, byte[][] values)
    {
        const int axisSize = 8;
        var offsetsAt = HeaderSize + (axisSize * axes.Length);
        var table = new List<byte>();
        Word(table, 1);
        Word(table, StatMinor);
        Word(table, axisSize);
        Word(table, axes.Length);
        DWord(table, HeaderSize);
        Word(table, values.Length);
        DWord(table, offsetsAt);
        Word(table, fallback);
        foreach (var (tag, nameId, ordering) in axes)
        {
            DWord(table, (int)tag);
            Word(table, nameId);
            Word(table, ordering);
        }

        var next = sizeof(ushort) * values.Length;
        foreach (var value in values)
        {
            Word(table, next);
            next += value.Length;
        }

        foreach (var value in values)
        {
            table.AddRange(value);
        }

        return [.. table];
    }

    /// <summary>Creates an axis value of format 1.</summary>
    /// <param name="axis">The index of the design axis.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="nameId">The name identifier.</param>
    /// <param name="value">The value.</param>
    /// <returns>The axis value.</returns>
    private static byte[] Single(int axis, int flags, int nameId, double value)
    {
        var bytes = new List<byte>();
        Word(bytes, FormatSingle);
        Word(bytes, axis);
        Word(bytes, flags);
        Word(bytes, nameId);
        Fixed16(bytes, value);
        return [.. bytes];
    }

    /// <summary>Creates an axis value of format 2.</summary>
    /// <param name="axis">The index of the design axis.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="nameId">The name identifier.</param>
    /// <param name="nominal">The nominal value.</param>
    /// <param name="minimum">The start of the range.</param>
    /// <param name="maximum">The end of the range.</param>
    /// <returns>The axis value.</returns>
    private static byte[] Range(int axis, int flags, int nameId, double nominal, double minimum, double maximum)
    {
        var bytes = new List<byte>();
        Word(bytes, FormatRange);
        Word(bytes, axis);
        Word(bytes, flags);
        Word(bytes, nameId);
        Fixed16(bytes, nominal);
        Fixed16(bytes, minimum);
        Fixed16(bytes, maximum);
        return [.. bytes];
    }

    /// <summary>Creates an axis value of format 3.</summary>
    /// <param name="axis">The index of the design axis.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="nameId">The name identifier.</param>
    /// <param name="value">The value.</param>
    /// <param name="linked">The linked value.</param>
    /// <returns>The axis value.</returns>
    private static byte[] Linked(int axis, int flags, int nameId, double value, double linked)
    {
        var bytes = new List<byte>();
        Word(bytes, FormatLinked);
        Word(bytes, axis);
        Word(bytes, flags);
        Word(bytes, nameId);
        Fixed16(bytes, value);
        Fixed16(bytes, linked);
        return [.. bytes];
    }

    /// <summary>Creates an axis value of format 4.</summary>
    /// <param name="nameId">The name identifier.</param>
    /// <param name="records">The design axis index and value of each axis.</param>
    /// <returns>The axis value.</returns>
    private static byte[] Multi(int nameId, params (int Axis, double Value)[] records)
    {
        var bytes = new List<byte>();
        Word(bytes, FormatMulti);
        Word(bytes, records.Length);
        Word(bytes, 0);
        Word(bytes, nameId);
        foreach (var (axis, value) in records)
        {
            Word(bytes, axis);
            Fixed16(bytes, value);
        }

        return [.. bytes];
    }

    /// <summary>Appends a 16-bit big-endian number.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The number.</param>
    private static void Word(List<byte> bytes, int value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(buffer, (ushort)value);
        bytes.AddRange(buffer.ToArray());
    }

    /// <summary>Appends a 32-bit big-endian number.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The number.</param>
    private static void DWord(List<byte> bytes, int value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(buffer, value);
        bytes.AddRange(buffer.ToArray());
    }

    /// <summary>Appends a 16.16 fixed-point number.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The number.</param>
    private static void Fixed16(List<byte> bytes, double value) => DWord(bytes, (int)(value * Fixed));
}
