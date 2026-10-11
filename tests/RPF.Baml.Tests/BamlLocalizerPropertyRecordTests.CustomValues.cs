// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Markup.Localizer;

namespace RPF.Baml.Tests;

/// <summary>Checks that a changed custom value is written as the binary record that WPF's BAML writer writes for it.</summary>
public sealed partial class BamlLocalizerPropertyRecordTests
{
    /// <summary>The name of the serializer of the dependency properties.</summary>
    private const string DependencyPropertySerializer = "System.Windows.Markup.DependencyPropertyConverter";

    /// <summary>The tag of a brush that is stored as the text of its color.</summary>
    private const byte OtherBrushTag = 2;

    /// <summary>The kind byte of a number that is stored as a double.</summary>
    private const byte DoubleNumber = 5;

    /// <summary>The number of custom records that a translated setter has.</summary>
    private const int SetterCustomRecords = 2;

    /// <summary>The length of the type identifier and of the length byte that start the name of a dependency property.</summary>
    private const int TypeAndLengthSize = 3;

    /// <summary>The numbers of the data of a collection of one point.</summary>
    private const string PointCountData = "1 1 2";

    /// <summary>The bytes of the data of a collection of one integer.</summary>
    private const string IntegerCountData = "1 1 0 0 0 5 0 0 0";

    /// <summary>The name of the serializer of the booleans.</summary>
    private const string BooleanSerializer = "BooleanConverter";

    /// <summary>The name of the serializer of the brushes.</summary>
    private const string BrushSerializer = "XamlBrushSerializer";

    /// <summary>The name of the serializer of the point collections.</summary>
    private const string PointSerializer = "XamlPointCollectionSerializer";

    /// <summary>The name of the serializer of the path data.</summary>
    private const string PathSerializer = "XamlPathDataSerializer";

    /// <summary>The name of the serializer of the integer collections.</summary>
    private const string Int32Serializer = "XamlInt32CollectionSerializer";

    /// <summary>The name of the serializer of the collections of three-dimensional points.</summary>
    private const string Point3DSerializer = "XamlPoint3DCollectionSerializer";

    /// <summary>The name of the serializer of the collections of three-dimensional vectors.</summary>
    private const string Vector3DSerializer = "XamlVector3DCollectionSerializer";

    /// <summary>The known property that is the background of a control.</summary>
    private const string BackgroundProperty = "Control_Background";

    /// <summary>A number that has more than six decimals.</summary>
    private const double LongFraction = 0.1234567;

    /// <summary>A number that is too big for the scaled integer.</summary>
    private const double BigNumber = 4096;

    /// <summary>The bytes of the integers that the first integer does not choose the storage of.</summary>
    private static readonly byte[] FirstIntegerExpected = [ByteIntegers, 3, 0, 0, 0, 251, 3, 9];

    /// <summary>The bytes of the false boolean.</summary>
    private static readonly byte[] FalseBytes = [0];

    /// <summary>The bytes of the lime brush.</summary>
    private static readonly byte[] LimeBytes = [PackedBrushTag, 0x00, 0xFF, 0x00, 0xFF];

    /// <summary>The key of the enabled flag of the button.</summary>
    private static readonly BamlLocalizableResourceKey EnabledKey = new(ButtonUid, "System.Windows.UIElement", "IsEnabled");

    /// <summary>The key of the horizontal alignment of the button.</summary>
    private static readonly BamlLocalizableResourceKey AlignmentKey = new(ButtonUid, "System.Windows.FrameworkElement", nameof(HorizontalAlignment));

    /// <summary>The key of the background of the button.</summary>
    private static readonly BamlLocalizableResourceKey BackgroundKey = new(ButtonUid, "System.Windows.Controls.Control", "Background");

    /// <summary>The key of the points of the polygon.</summary>
    private static readonly BamlLocalizableResourceKey PointsKey = new(ButtonUid, PolygonClass, PointsName);

    /// <summary>The key of the triangle indices of the mesh.</summary>
    private static readonly BamlLocalizableResourceKey IndicesKey = new(ButtonUid, MeshClass, TriangleIndicesName);

    /// <summary>The key of the positions of the mesh.</summary>
    private static readonly BamlLocalizableResourceKey PositionsKey = new(ButtonUid, MeshClass, "Positions");

    /// <summary>The key of the normals of the mesh.</summary>
    private static readonly BamlLocalizableResourceKey NormalsKey = new(ButtonUid, MeshClass, "Normals");

    /// <summary>The key of the data of the path.</summary>
    private static readonly BamlLocalizableResourceKey PathKey = new(ButtonUid, "System.Windows.Shapes.Path", "Data");

    /// <summary>The key of the property of the setter.</summary>
    private static readonly BamlLocalizableResourceKey SetterPropertyKey = new(SetterUid, SetterClass, "Property");

    /// <summary>The key of the value of the setter.</summary>
    private static readonly BamlLocalizableResourceKey SetterValueKey = new(SetterUid, SetterClass, ValueName);

    /// <summary>A changed boolean is written as one byte.</summary>
    /// <param name="text">The translated value.</param>
    /// <param name="expected">The byte.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("True", (byte)1)]
    [Arguments("false", (byte)0)]
    [Arguments(" TRUE ", (byte)1)]
    public async Task ChangedBooleanIsWrittenAsOneByte(string text, byte expected)
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty("UIElement_IsEnabled"), BooleanSerializer, [0]);

        var record = FindProperty(UpdateResource(bytes, EnabledKey, text));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyCustom);
        await Assert.That(record.Numbers[1]).IsEqualTo(SerializerId(BooleanSerializer));
        await Assert.That(record.Data).IsEquivalentTo(new[] { expected });
    }

    /// <summary>A boolean that is not one is refused with the exception of the converter, as WPF's writer does.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedBooleanThatIsNotOneThrows()
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty("UIElement_IsEnabled"), BooleanSerializer, [0]);

        await Assert.That(() => UpdateResource(bytes, EnabledKey, "Maybe")).Throws<FormatException>();
    }

    /// <summary>A changed enumeration is written as the unsigned integer of the member, whatever the case of its name.</summary>
    /// <param name="text">The translated value.</param>
    /// <param name="expected">The value of the member.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Left", 0)]
    [Arguments("center", 1)]
    [Arguments("RIGHT", 2)]
    [Arguments(" Stretch ", 3)]
    public async Task ChangedEnumerationIsWrittenAsTheValueOfTheMember(string text, int expected)
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty(AlignmentKnownProperty), EnumSerializer, [RightAlignment, 0, 0, 0]);

        var record = FindProperty(UpdateResource(bytes, AlignmentKey, text));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyCustom);
        await Assert.That(record.Numbers[1]).IsEqualTo(SerializerId(EnumSerializer));
        await Assert.That(record.Data).IsEquivalentTo(BitConverter.GetBytes(expected));
    }

    /// <summary>A name that is not a member of the enumeration is refused with the exception of WPF's writer.</summary>
    /// <param name="text">The translated value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Middle")]
    [Arguments("2")]
    [Arguments("Left,")]
    public async Task ChangedEnumerationThatNamesNoMemberThrows(string text)
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty(AlignmentKnownProperty), EnumSerializer, [RightAlignment, 0, 0, 0]);

        await Assert.That(() => UpdateResource(bytes, AlignmentKey, text)).Throws<XamlParseException>();
    }

    /// <summary>The value of a setter is typed by the dependency property that the setter names, also when both are translated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterValueIsTypedByTheChangedProperty()
    {
        var bytes = SetterDocument();
        var resources = Extract(bytes, false);
        resources[SetterPropertyKey].Content = "FrameworkElement.VerticalAlignment";
        resources[SetterValueKey].Content = "Bottom";

        var records = CustomRecords(Update(bytes, resources));

        await Assert.That(records.Count).IsEqualTo(SetterCustomRecords);
        await Assert.That(records[1].Data).IsEquivalentTo(BitConverter.GetBytes((int)VerticalAlignment.Bottom));
    }

    /// <summary>The value of a setter that is translated alone is typed by the property that the setter names before it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterValueIsTypedByTheUnchangedProperty()
    {
        var records = CustomRecords(UpdateResource(SetterDocument(), SetterValueKey, "Left"));

        await Assert.That(records[1].Data).IsEquivalentTo(BitConverter.GetBytes((int)HorizontalAlignment.Left));
    }

    /// <summary>A changed dependency property of a known owner is written as the identifier of the known property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedDependencyPropertyIsWrittenAsTheKnownProperty()
    {
        var records = CustomRecords(UpdateResource(SetterDocument(), SetterPropertyKey, "FrameworkElement.Width"));

        await Assert.That(records[0].Numbers[1]).IsEqualTo(SerializerId(DependencyPropertySerializer));
        await Assert.That(records[0].Data).IsEquivalentTo(BitConverter.GetBytes(BamlTestDocument.KnownProperty("FrameworkElement_Width")));
    }

    /// <summary>A changed dependency property of a known owner that is not a known property is written as the type and the name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedDependencyPropertyOfAKnownOwnerIsWrittenAsTypeAndName()
    {
        var records = CustomRecords(UpdateResource(SetterDocument(), SetterPropertyKey, "Canvas.Left"));

        List<byte> expected = [.. BitConverter.GetBytes((short)TypeId("System.Windows.Controls.Canvas")), 4, .. "Left"u8];
        await Assert.That(records[0].Numbers[1]).IsEqualTo(SerializerId(DependencyPropertySerializer) | TypeValueFlag);
        await Assert.That(records[0].Data).IsEquivalentTo(expected.ToArray());
    }

    /// <summary>A changed dependency property of an owner that the stream does not define defines the owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedDependencyPropertyOfAnUnknownOwnerDefinesTheOwner()
    {
        var output = UpdateResource(SetterDocument(), SetterPropertyKey, "DataGrid.CanUserAddRows");

        var record = CustomRecords(output)[0];

        var typeId = BitConverter.ToInt16(record.Data);
        await Assert.That(Map(output).GetTypeName(typeId)).IsEqualTo("System.Windows.Controls.DataGrid");
        await Assert.That(Encoding.UTF8.GetString(record.Data, TypeAndLengthSize, record.Data.Length - TypeAndLengthSize)).IsEqualTo("CanUserAddRows");
        await Assert.That(record.Numbers[1] & TypeValueFlag).IsEqualTo(TypeValueFlag);
    }

    /// <summary>A name that is not a dependency property is written as the text, which the loader reports when it is loaded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedDependencyPropertyThatIsNotOneIsWrittenAsText()
    {
        var record = PropertyRecords(UpdateResource(SetterDocument(), SetterPropertyKey, "FrameworkElement.NoSuchProperty"))[0];

        await Assert.That(record.Type).IsNotEqualTo(BamlRecordType.PropertyCustom);
    }

    /// <summary>A changed brush is written as its known color or as its text.</summary>
    /// <param name="text">The translated value.</param>
    /// <param name="knownColor">The known color that is written, or zero when the text is.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Blue", 0xFF0000FFU)]
    [Arguments("red", 0xFFFF0000U)]
    [Arguments(" Transparent ", 0x00FFFFFFU)]
    [Arguments("#80FF0000", 0U)]
    [Arguments(@"\#80FF0000", 0U)]
    [Arguments("#F00", 0U)]
    public async Task ChangedBrushIsWrittenAsKnownColorOrText(string text, uint knownColor)
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty(BackgroundProperty), BrushSerializer, PackedBrush());

        var record = FindProperty(UpdateResource(bytes, BackgroundKey, text));

        var trimmed = text.Replace("\\", string.Empty, StringComparison.Ordinal).Trim();
        List<byte> expected = knownColor != 0
            ? [PackedBrushTag, .. BitConverter.GetBytes(knownColor)]
            : [OtherBrushTag, (byte)trimmed.Length, .. Encoding.UTF8.GetBytes(trimmed)];
        await Assert.That(record.Numbers[1]).IsEqualTo(SerializerId(BrushSerializer));
        await Assert.That(record.Data).IsEquivalentTo(expected.ToArray());
    }

    /// <summary>A brush text that is too short to be a color is refused with the exception of WPF's writer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedBrushThatIsTooShortThrows()
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty(BackgroundProperty), BrushSerializer, PackedBrush());

        await Assert.That(() => UpdateResource(bytes, BackgroundKey, "Re")).Throws<XamlParseException>();
    }

    /// <summary>The canonical text of a known brush that was read is written as the known color, and that of one that was not as text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BrushTextOfAKnownBrushThatWasReadIsWrittenAsTheKnownColor()
    {
        var yellowGreen = (byte[])[PackedBrushTag, 0x32, 0xCD, 0x9A, 0xFF];
        var bytes = CustomDocument(BamlTestDocument.KnownProperty(BackgroundProperty), BrushSerializer, yellowGreen);

        var known = FindProperty(UpdateResource(bytes, BackgroundKey, @"\#FF9ACD32 "));
        var other = FindProperty(UpdateResource(bytes, BackgroundKey, @"\#FFDEB887 "));

        await Assert.That(known.Data).IsEquivalentTo(yellowGreen);
        await Assert.That(other.Data[0]).IsEqualTo(OtherBrushTag);
    }

    /// <summary>A changed point collection is written as the count and the numbers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedPointCollectionIsWrittenAsNumbers()
    {
        var bytes = CustomDocument(PointsAttribute, PointSerializer, Doubles(PointCountData));

        var record = FindProperty(UpdateResource(bytes, PointsKey, "0,0 1,2 -1,0.5"));

        await Assert.That(record.Numbers[1]).IsEqualTo(SerializerId(PointSerializer));
        await Assert.That(record.Data).IsEquivalentTo(Doubles("3 0 0 1 2 -1 0.5"));
    }

    /// <summary>A number that has more than six decimals, or does not fit the scaled integer, is stored as a double.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumbersWithoutAScaledIntegerAreStoredAsDoubles()
    {
        var bytes = CustomDocument(PointsAttribute, PointSerializer, Doubles(PointCountData));

        var record = FindProperty(UpdateResource(bytes, PointsKey, "0.1234567,4096"));

        List<byte> expected = [.. BitConverter.GetBytes(1U), DoubleNumber, .. BitConverter.GetBytes(LongFraction), DoubleNumber, .. BitConverter.GetBytes(BigNumber)];
        await Assert.That(record.Data).IsEquivalentTo(expected.ToArray());
    }

    /// <summary>A changed collection of three-dimensional points or vectors is written as the count and the numbers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedThreeDimensionalCollectionsAreWrittenAsNumbers()
    {
        var points = CustomDocument(PositionsAttribute, Point3DSerializer, Doubles("1 1 2 3"));
        var vectors = CustomDocument(NormalsAttribute, Vector3DSerializer, Doubles("1 0 0 1"));

        var pointRecord = FindProperty(UpdateResource(points, PositionsKey, "1,2,3 0,0,-1"));
        var vectorRecord = FindProperty(UpdateResource(vectors, NormalsKey, "0,0,1 0,1,0"));

        await Assert.That(pointRecord.Data).IsEquivalentTo(Doubles("2 1 2 3 0 0 -1"));
        await Assert.That(vectorRecord.Data).IsEquivalentTo(Doubles("2 0 0 1 0 1 0"));
    }

    /// <summary>A changed collection of integers takes the storage that WPF's serializer chooses.</summary>
    /// <param name="text">The translated value.</param>
    /// <param name="expected">The bytes of the collection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("0 1 2 3", new byte[] { ConsecutiveIntegers, 4, 0, 0, 0, 0, 0, 0, 0 })]
    [Arguments("5 3 9", new byte[] { ByteIntegers, 3, 0, 0, 0, 5, 3, 9 })]
    [Arguments("1,300", new byte[] { ShortIntegers, 2, 0, 0, 0, 1, 0, 44, 1 })]
    [Arguments("7 70000 2", new byte[] { WideIntegers, 3, 0, 0, 0, 7, 0, 0, 0, 112, 17, 1, 0, 2, 0, 0, 0 })]
    [Arguments("4", new byte[] { ConsecutiveIntegers, 1, 0, 0, 0, 4, 0, 0, 0 })]
    [Arguments("3 -2 8", new byte[] { WideIntegers, 3, 0, 0, 0, 3, 0, 0, 0, 254, 255, 255, 255, 8, 0, 0, 0 })]
    public async Task ChangedIntegerCollectionTakesTheStorageOfTheSerializer(string text, byte[] expected)
    {
        var bytes = CustomDocument(IndicesAttribute, Int32Serializer, Bytes(IntegerCountData));

        var record = FindProperty(UpdateResource(bytes, IndicesKey, text));

        await Assert.That(record.Data).IsEquivalentTo(expected);
    }

    /// <summary>The first integer takes no part in the choice of the storage, as in WPF's serializer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstIntegerDoesNotChooseTheStorage()
    {
        var bytes = CustomDocument(IndicesAttribute, Int32Serializer, Bytes(IntegerCountData));

        var record = FindProperty(UpdateResource(bytes, IndicesKey, "-5 3 9"));

        await Assert.That(record.Data).IsEquivalentTo(FirstIntegerExpected);
    }

    /// <summary>Changed path data is written as the figures with the same operations and flags as WPF's parser makes.</summary>
    /// <param name="text">The translated value.</param>
    /// <param name="expected">The bytes of the geometry.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("M 0,0 L 1,2", new byte[] { 0xD0, 0, 0, 0, 0, 0, 0, 0, 0, 0xD1, 0x40, 0x42, 0x0F, 0, 0x80, 0x84, 0x1E, 0, 0x09, 0x08 })]
    [Arguments("F1 M 0,0 L 10,20 Z", new byte[] { 0xF0, 0, 0, 0, 0, 0, 0, 0, 0, 0xD1, 0x80, 0x96, 0x98, 0, 0x00, 0x2D, 0x31, 1, 0x19, 0x08 })]
    [Arguments("m 1,1 l 1,1", new byte[] { 0xD0, 0x40, 0x42, 0x0F, 0, 0x40, 0x42, 0x0F, 0, 0xD1, 0x80, 0x84, 0x1E, 0, 0x80, 0x84, 0x1E, 0, 0x09, 0x08 })]
    [Arguments("", new byte[] { 0x09, 0x08 })]
    public async Task ChangedPathDataIsWrittenAsFigures(string text, byte[] expected)
    {
        var bytes = CustomDocument(DataAttribute, PathSerializer, PathData());

        var record = FindProperty(UpdateResource(bytes, PathKey, text));

        await Assert.That(record.Numbers[1]).IsEqualTo(SerializerId(PathSerializer));
        await Assert.That(record.Data).IsEquivalentTo(expected);
    }

    /// <summary>Path data that is not valid is refused with the exception of WPF's parser.</summary>
    /// <param name="text">The translated value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("L 1,2")]
    [Arguments("M 0,0 X")]
    [Arguments("F2 M 0,0")]
    [Arguments("M 0,,0")]
    public async Task ChangedPathDataThatIsNotValidThrows(string text)
    {
        var bytes = CustomDocument(DataAttribute, PathSerializer, PathData());

        await Assert.That(() => UpdateResource(bytes, PathKey, text)).Throws<FormatException>();
    }

    /// <summary>A property that the document does not have is created with the binary form of its type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreatedBooleanPropertyIsWrittenAsOneByte()
    {
        var bytes = Single(BamlRecordType.Property, [Content()], "Hello");
        var resources = Extract(bytes, false);
        resources.Add(EnabledKey, new("False", null, LocalizationCategory.None, true, true));

        var records = CustomRecords(Update(bytes, resources));

        await Assert.That(records.Count).IsEqualTo(1);
        await Assert.That(records[0].Numbers[1]).IsEqualTo(SerializerId(BooleanSerializer));
        await Assert.That(records[0].Data).IsEquivalentTo(FalseBytes);
    }

    /// <summary>A property that is a string in the document and has a type with a serializer is written with the binary form.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringRecordOfABrushPropertyIsWrittenWithTheBrushSerializer()
    {
        var bytes = Single(BamlRecordType.Property, [BamlTestDocument.KnownProperty(BackgroundProperty)], "Green");

        var record = FindProperty(UpdateResource(bytes, BackgroundKey, "Lime"));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyCustom);
        await Assert.That(record.Data).IsEquivalentTo(LimeBytes);
    }

    /// <summary>A custom value that is changed reads back as the text that the loader converts.</summary>
    /// <param name="property">The known property of the record.</param>
    /// <param name="serializer">The serializer of the record.</param>
    /// <param name="data">The bytes of the record.</param>
    /// <param name="attribute">The owner, the name and the translated value, separated by a vertical bar.</param>
    /// <param name="expected">The text that extraction gives for the translation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("UIElement_IsEnabled", BooleanSerializer, new byte[] { 0 }, "System.Windows.UIElement|IsEnabled|true", "True")]
    [Arguments(AlignmentKnownProperty, EnumSerializer, new byte[] { 2, 0, 0, 0 }, "System.Windows.FrameworkElement|HorizontalAlignment|center", "Center")]
    [Arguments(BackgroundProperty, BrushSerializer, new byte[] { 1, 0xFF, 0x66, 0x33, 0xFF }, "System.Windows.Controls.Control|Background|Blue", @"\#FF0000FF")]
    [Arguments(BackgroundProperty, BrushSerializer, new byte[] { 1, 0xFF, 0x66, 0x33, 0xFF }, "System.Windows.Controls.Control|Background|#80336699", @"\#80336699")]
    public async Task ChangedCustomValueReadsBackAsText(string property, string serializer, byte[] data, string attribute, string expected)
    {
        var bytes = CustomDocument(BamlTestDocument.KnownProperty(property), serializer, data);
        var parts = attribute.Split('|');
        BamlLocalizableResourceKey key = new(ButtonUid, parts[0], parts[1]);

        var again = Extract(UpdateResource(bytes, key, parts[2]), false);

        await Assert.That(again[key].Content).IsEqualTo(expected);
    }

    /// <summary>The text that extraction reads back from a written binary form compiles to the same bytes, so that the decoders and the encoders agree.</summary>
    /// <param name="attribute">The attribute of the record.</param>
    /// <param name="serializer">The serializer of the record.</param>
    /// <param name="owner">The full name of the owner type.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="text">The translated value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(PointsAttribute, PointSerializer, PolygonClass, PointsName, "0,0 1,2 -1,0.5 3.25,100")]
    [Arguments(IndicesAttribute, "XamlInt32CollectionSerializer", MeshClass, TriangleIndicesName, "0 1 2 2 1 3")]
    [Arguments(IndicesAttribute, "XamlInt32CollectionSerializer", MeshClass, TriangleIndicesName, "0 1 2 3 4")]
    [Arguments(PositionsAttribute, "XamlPoint3DCollectionSerializer", MeshClass, "Positions", "1,2,3 0,0,-1 0.5,0.25,4")]
    [Arguments(NormalsAttribute, "XamlVector3DCollectionSerializer", MeshClass, "Normals", "0,0,1 0,1,0")]
    [Arguments(DataAttribute, PathSerializer, "System.Windows.Shapes.Path", "Data", "F1 M 0,0 L 10,20 L 5,5 Z")]
    [Arguments(DataAttribute, PathSerializer, "System.Windows.Shapes.Path", "Data", "M 1,1 C 2,2 3,3 4,4 Q 5,5 6,6 Z")]
    public async Task ReadBackTextOfAWrittenValueCompilesToTheSameBytes(long attribute, string serializer, string owner, string name, string text)
    {
        var bytes = CustomDocument(attribute, serializer, PlaceholderData(serializer));
        BamlLocalizableResourceKey key = new(ButtonUid, owner, name);
        var written = UpdateResource(bytes, key, text);

        var readBack = Extract(written, false)[key].Content;
        var again = FindProperty(UpdateResource(written, key, $"{readBack} "));

        await Assert.That(again.Data).IsEquivalentTo(FindProperty(written).Data);
    }

    /// <summary>Creates a document that has a button with a custom record and no other property.</summary>
    /// <param name="attributeId">The identifier of the attribute of the record.</param>
    /// <param name="serializer">The name of the serializer.</param>
    /// <param name="data">The data of the record.</param>
    /// <returns>The bytes of the document.</returns>
    private static byte[] CustomDocument(long attributeId, string serializer, byte[] data)
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        document.Add(BamlRecordType.PropertyCustom, [attributeId, SerializerId(serializer)]).SetData(data);
        return document.EndElement().End().ToBytes();
    }

    /// <summary>Creates valid data for the record of a serializer, which a test replaces.</summary>
    /// <param name="serializer">The name of the serializer.</param>
    /// <returns>The bytes.</returns>
    private static byte[] PlaceholderData(string serializer) => serializer switch
    {
        PointSerializer => Doubles(PointCountData),
        Int32Serializer => Bytes(IntegerCountData),
        Point3DSerializer => Doubles("1 1 2 3"),
        Vector3DSerializer => Doubles("1 0 0 1"),
        _ => PathData(),
    };

    /// <summary>Applies a translation of one resource to a document.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <param name="key">The key of the resource.</param>
    /// <param name="text">The translation.</param>
    /// <returns>The localized BAML.</returns>
    private static byte[] UpdateResource(byte[] bytes, BamlLocalizableResourceKey key, string text)
    {
        var resources = Extract(bytes, false);
        resources[key].Content = text;
        return Update(bytes, resources);
    }

    /// <summary>Gets the property records of a document that hold a string, a custom value or a converted value.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>The records in order.</returns>
    private static List<BamlRecord> PropertyRecords(byte[] bytes)
    {
        List<BamlRecord> records = [];
        foreach (var record in BamlRecordParser.Parse(bytes).Records)
        {
            if (record.Type is BamlRecordType.Property or BamlRecordType.PropertyCustom or BamlRecordType.PropertyWithConverter)
            {
                records.Add(record);
            }
        }

        return records;
    }

    /// <summary>Gets the PropertyCustom records of a document.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>The records in order.</returns>
    private static List<BamlRecord> CustomRecords(byte[] bytes)
    {
        List<BamlRecord> records = [];
        foreach (var record in BamlRecordParser.Parse(bytes).Records)
        {
            if (record.Type == BamlRecordType.PropertyCustom)
            {
                records.Add(record);
            }
        }

        return records;
    }
}
