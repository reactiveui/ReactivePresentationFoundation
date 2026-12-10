// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup.Localizer;
using System.Windows.Media;

namespace RPF.Baml.Tests;

/// <summary>
/// Checks that the localizer offers the properties of the records PropertyTypeReference, PropertyWithExtension,
/// PropertyWithStaticResourceId and PropertyCustom with the text that WPF gives them, and writes changed values back.
/// </summary>
public sealed class BamlLocalizerPropertyRecordTests
{
    /// <summary>The Uid of the button.</summary>
    private const string ButtonUid = "Button_1";

    /// <summary>The Uid of the setter.</summary>
    private const string SetterUid = "Setter_1";

    /// <summary>The full name of the class that declares the content of a button.</summary>
    private const string ContentOwner = "System.Windows.Controls.ContentControl";

    /// <summary>The name of the content property.</summary>
    private const string ContentProperty = "Content";

    /// <summary>The XML namespace of the presentation types.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XML namespace of the language directives.</summary>
    private const string DefinitionNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The full name of the type of the button.</summary>
    private const string ButtonClass = "System.Windows.Controls.Button";

    /// <summary>The full name of the type of the label.</summary>
    private const string LabelClass = "System.Windows.Controls.Label";

    /// <summary>The full name of the type of the setter.</summary>
    private const string SetterClass = "System.Windows.Setter";

    /// <summary>The full name of the dynamic resource extension.</summary>
    private const string DynamicResourceClass = "System.Windows.DynamicResourceExtension";

    /// <summary>The full name of the type of a mesh.</summary>
    private const string MeshClass = "System.Windows.Media.Media3D.MeshGeometry3D";

    /// <summary>The key of the string table.</summary>
    private const string ResourceKey = "ButtonBrush";

    /// <summary>The identifier of the assembly of the presentation framework in the stream.</summary>
    private const long FrameworkAssembly = 0;

    /// <summary>The identifier of the assembly of the presentation core in the stream.</summary>
    private const long CoreAssembly = 1;

    /// <summary>The identifier of the first attribute of the stream, which names a static member.</summary>
    private const long MemberAttribute = 0;

    /// <summary>The identifier of the attribute that holds the property of a setter.</summary>
    private const long SetterPropertyAttribute = 1;

    /// <summary>The identifier of the attribute that holds the value of a setter.</summary>
    private const long SetterValueAttribute = 2;

    /// <summary>The identifier of the attribute that holds the points of a polygon.</summary>
    private const long PointsAttribute = 3;

    /// <summary>The identifier of the attribute that holds the data of a path.</summary>
    private const long DataAttribute = 4;

    /// <summary>The identifier of the attribute that holds the triangle indices of a mesh.</summary>
    private const long IndicesAttribute = 5;

    /// <summary>The identifier of the attribute that holds the positions of a mesh.</summary>
    private const long PositionsAttribute = 6;

    /// <summary>The identifier of the attribute that holds the normals of a mesh.</summary>
    private const long NormalsAttribute = 7;

    /// <summary>The enumeration value of a right alignment.</summary>
    private const byte RightAlignment = 2;

    /// <summary>The kind byte of a number that is zero.</summary>
    private const byte ZeroNumber = 1;

    /// <summary>The kind byte of a number that is one.</summary>
    private const byte OneNumber = 2;

    /// <summary>The kind byte of a number that is minus one.</summary>
    private const byte MinusOneNumber = 3;

    /// <summary>The kind byte of a number that is stored as an integer in millionths.</summary>
    private const byte ScaledInteger = 4;

    /// <summary>The number of millionths in one.</summary>
    private const double ScaleFactor = 1_000_000;

    /// <summary>The kind of an integer collection whose members are consecutive.</summary>
    private const byte ConsecutiveIntegers = 1;

    /// <summary>The kind of an integer collection that is stored in bytes.</summary>
    private const byte ByteIntegers = 2;

    /// <summary>The kind of an integer collection that is stored in unsigned shorts.</summary>
    private const byte ShortIntegers = 3;

    /// <summary>The kind of an integer collection that is stored in integers.</summary>
    private const byte WideIntegers = 4;

    /// <summary>The operation that adds a line.</summary>
    private const byte LineToOp = 1;

    /// <summary>The operation that ends a geometry.</summary>
    private const byte ClosedOp = 8;

    /// <summary>The x coordinate of the end of the line of the path.</summary>
    private const double PathEndX = 1;

    /// <summary>The y coordinate of the end of the line of the path.</summary>
    private const double PathEndY = 2;

    /// <summary>The serializer of the values of enumerations.</summary>
    private const string EnumSerializer = "EnumConverter";

    /// <summary>The name of the known property that holds the horizontal alignment.</summary>
    private const string AlignmentKnownProperty = "FrameworkElement_HorizontalAlignment";

    /// <summary>The full name of the type of the polygon.</summary>
    private const string PolygonClass = "System.Windows.Shapes.Polygon";

    /// <summary>The name of the points property of a polygon.</summary>
    private const string PointsName = "Points";

    /// <summary>The name of the triangle indices property of a mesh.</summary>
    private const string TriangleIndicesName = "TriangleIndices";

    /// <summary>The name of the value property of a setter.</summary>
    private const string ValueName = "Value";

    /// <summary>The flag that a figure is filled.</summary>
    private const byte FilledFlag = 0x10;

    /// <summary>The flag that a line is stroked.</summary>
    private const byte StrokedFlag = 0x10;

    /// <summary>The flag that the first coordinate is a scaled integer.</summary>
    private const byte ScaledXFlag = 0x40;

    /// <summary>The flag that the second coordinate is a scaled integer.</summary>
    private const byte ScaledYFlag = 0x80;

    /// <summary>The packed color that the brush of the test stores.</summary>
    private const uint BrushColor = 0xFF336699;

    /// <summary>The flag of an extension record whose key is a type.</summary>
    private const long TypeValueFlag = 0x4000;

    /// <summary>The flag of an extension record whose key is a static member.</summary>
    private const long StaticValueFlag = 0x2000;

    /// <summary>The negative identifier of no system resource, which is outside of every range of WPF's SystemResourceKeyID.</summary>
    private const long UnknownSystemKeyId = -2000;

    /// <summary>The number of identifiers of the original system resource keys, which is the distance between a key and its value.</summary>
    private const long SystemResourceKeyEnd = 232;

    /// <summary>The comment document that declares the content of the button readable.</summary>
    private const string ReadableComments =
        "<LocalizableAssembly><LocalizationDirectives Uid=\"Button_1\" Attributes=\"Content(Readable)\"/></LocalizableAssembly>";

    /// <summary>The number of bytes of a packed color with its tag.</summary>
    private const int PackedBrushLength = 5;

    /// <summary>The tag of a packed brush.</summary>
    private const byte PackedBrushTag = 1;

    /// <summary>The type reference of the button is offered as a markup extension when the comments declare it readable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeReferenceIsOfferedAsTypeExtension()
    {
        var bytes = Single(BamlRecordType.PropertyTypeReference, [Content(), TypeId(ButtonClass)]);

        var resources = Extract(bytes, true);

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo("{x:Type Button}");
    }

    /// <summary>A markup extension is not offered unless the comments declare it readable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupExtensionsAreOnlyOfferedWhenReadable()
    {
        var bytes = Single(BamlRecordType.PropertyTypeReference, [Content(), TypeId(ButtonClass)]);

        var resources = Extract(bytes, false);

        await Assert.That(resources.Contains(new(ButtonUid, ContentOwner, ContentProperty))).IsFalse();
    }

    /// <summary>The extension records give the text of a dynamic resource, a static resource, a static extension and a template binding.</summary>
    /// <param name="extension">The full name of the extension type.</param>
    /// <param name="flags">The flags of the value.</param>
    /// <param name="valueId">The identifier of the value.</param>
    /// <param name="expected">The text that the property is offered with.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(DynamicResourceClass, 0L, 0L, "{DynamicResource ButtonBrush}")]
    [Arguments("System.Windows.StaticResourceExtension", 0L, 0L, "{StaticResource ButtonBrush}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, MemberAttribute, "{x:Static Brushes.Red}")]
    [Arguments(DynamicResourceClass, StaticValueFlag, MemberAttribute, "{DynamicResource {x:Static Brushes.Red}}")]
    public async Task ExtensionRecordsGiveTheTextOfTheExtension(string extension, long flags, long valueId, string expected)
    {
        var bytes = Single(BamlRecordType.PropertyWithExtension, [Content(), ExtensionId(extension) | flags, valueId]);

        var resources = Extract(bytes, true);

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo(expected);
    }

    /// <summary>A resource whose key is a type extension is offered with the type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResourceKeyThatIsATypeExtensionIsOfferedWithTheType()
    {
        var bytes = Single(
            BamlRecordType.PropertyWithExtension,
            [Content(), ExtensionId("System.Windows.StaticResourceExtension") | TypeValueFlag, TypeId(ButtonClass)]);

        var resources = Extract(bytes, true);

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo("{StaticResource {x:Type Button}}");
    }

    /// <summary>A template binding to a known property names the owner and the property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateBindingNamesTheKnownProperty()
    {
        var bytes = Single(
            BamlRecordType.PropertyWithExtension,
            [Content(), ExtensionId("System.Windows.TemplateBindingExtension"), BamlTestDocument.KnownProperty("Control_Background")]);

        var resources = Extract(bytes, true);

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo("{TemplateBinding Control.Background}");
    }

    /// <summary>A reference to a system resource is offered with the static member that it names, as WPF's BamlReader gives it.</summary>
    /// <param name="extension">The full name of the extension type.</param>
    /// <param name="flags">The flags of the value.</param>
    /// <param name="valueId">The negative BAML identifier of the system resource.</param>
    /// <param name="expected">The text that the property is offered with.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(DynamicResourceClass, StaticValueFlag, -1L, "{DynamicResource {x:Static SystemColors.ActiveBorderBrushKey}}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, -(SystemResourceKeyEnd + 1L), "{x:Static SystemColors.ActiveBorderBrush}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, -63L, "{x:Static SystemFonts.CaptionFontSizeKey}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, -95L, "{x:Static SystemParameters.ThinHorizontalBorderHeightKey}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, -219L, "{x:Static MenuItem.SeparatorStyleKey}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, -224L, "{x:Static ToolBar.ButtonStyleKey}")]
    [Arguments("System.Windows.Markup.StaticExtension", 0L, -((2L * SystemResourceKeyEnd) + 1L), "{x:Static SystemColors.InactiveSelectionHighlightBrushKey}")]
    public async Task SystemResourceKeysAreOfferedAsStaticMembers(string extension, long flags, long valueId, string expected)
    {
        var bytes = Single(BamlRecordType.PropertyWithExtension, [Content(), ExtensionId(extension) | flags, valueId]);

        var resources = Extract(bytes, true);

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo(expected);
        await Assert.That(Update(bytes, resources)).IsEquivalentTo(bytes);
    }

    /// <summary>A negative identifier that names no system resource is carried through and not offered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownSystemResourceIdentifiersAreNotOffered()
    {
        var bytes = Single(
            BamlRecordType.PropertyWithExtension,
            [Content(), ExtensionId(DynamicResourceClass) | StaticValueFlag, UnknownSystemKeyId]);

        var resources = Extract(bytes, true);

        await Assert.That(resources.Contains(new(ButtonUid, ContentOwner, ContentProperty))).IsFalse();
        await Assert.That(Update(bytes, resources)).IsEquivalentTo(bytes);
    }

    /// <summary>A static resource reference of a deferred value takes its key from the resources of the key of the value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticResourceIdTakesTheResourceOfItsKey()
    {
        var document = Header();
        _ = document.Element("System.Windows.ResourceDictionary");
        _ = document.Add(BamlRecordType.DeferableContentStart, [0]);
        _ = document.Add(BamlRecordType.DefAttributeKeyString, [0, 0, 0, 0]);
        _ = document.Add(BamlRecordType.OptimizedStaticResource, [0, 0]);
        _ = document.Add(BamlRecordType.DefAttributeKeyString, [0, 0, 0, 0]);
        _ = document.Add(BamlRecordType.OptimizedStaticResource, [0, 0]);
        _ = document.Add(BamlRecordType.OptimizedStaticResource, [1, TypeId(ButtonClass)]);
        _ = document.Element(ButtonClass, ButtonUid);
        _ = document.Add(BamlRecordType.PropertyWithStaticResourceId, [Content(), 0]);
        _ = document.EndElement();
        _ = document.Element(ButtonClass, "Button_2");
        _ = document.Add(BamlRecordType.PropertyWithStaticResourceId, [Content(), 1]);
        var bytes = document.EndElement().EndElement().End().ToBytes();

        using StringReader comments = new(
            "<LocalizableAssembly><LocalizationDirectives Uid=\"Button_1\" Attributes=\"Content(Readable)\"/>"
            + "<LocalizationDirectives Uid=\"Button_2\" Attributes=\"Content(Readable)\"/></LocalizableAssembly>");
        await using MemoryStream stream = new(bytes);
        var resources = new BamlLocalizer(stream, null, comments).ExtractResources();

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo("{StaticResource ButtonBrush}");
        await Assert.That(resources[new("Button_2", ContentOwner, ContentProperty)].Content).IsEqualTo("{StaticResource {x:Type Button}}");
    }

    /// <summary>A boolean, an enumeration and a brush of custom properties are offered as the text that their converters give.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomPropertiesAreOfferedAsText()
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty("UIElement_IsEnabled"), SerializerId("BooleanConverter")])
            .SetData([0]);
        document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty(AlignmentKnownProperty), SerializerId(EnumSerializer)])
            .SetData([1, 0, 0, 0]);
        document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty("Control_Background"), SerializerId("XamlBrushSerializer")])
            .SetData(PackedBrush());
        var bytes = document.EndElement().End().ToBytes();

        var resources = Extract(bytes, false);

        await Assert.That(resources[new(ButtonUid, "System.Windows.UIElement", "IsEnabled")].Content).IsEqualTo("False");
        await Assert.That(resources[new(ButtonUid, "System.Windows.FrameworkElement", nameof(HorizontalAlignment))].Content).IsEqualTo("Center");
        await Assert.That(resources[new(ButtonUid, "System.Windows.Controls.Control", "Background")].Content).IsEqualTo(@"\#FF336699");
        await Assert.That(Update(bytes, resources)).IsEquivalentTo(bytes);
    }

    /// <summary>The collections and the path that the five other serializers store are offered in the text that their type converters give.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionAndPathSerializersAreOfferedAsText()
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        document.Add(BamlRecordType.PropertyCustom, [PointsAttribute, SerializerId("XamlPointCollectionSerializer")])
            .SetData(Doubles("2 1 2 3.5 -1"));
        document.Add(BamlRecordType.PropertyCustom, [IndicesAttribute, SerializerId("XamlInt32CollectionSerializer")])
            .SetData(Bytes("1 3 0 0 0 5 0 0 0"));
        document.Add(BamlRecordType.PropertyCustom, [PositionsAttribute, SerializerId("XamlPoint3DCollectionSerializer")])
            .SetData(Doubles("1 1 2 3"));
        document.Add(BamlRecordType.PropertyCustom, [NormalsAttribute, SerializerId("XamlVector3DCollectionSerializer")])
            .SetData(Doubles("2 0 0 1 0 1 0"));
        document.Add(BamlRecordType.PropertyCustom, [DataAttribute, SerializerId("XamlPathDataSerializer")])
            .SetData(PathData());
        var bytes = document.EndElement().End().ToBytes();

        var resources = Extract(bytes, false);

        await Assert.That(resources[new(ButtonUid, PolygonClass, PointsName)].Content).IsEqualTo("1,2 3.5,-1");
        await Assert.That(resources[new(ButtonUid, MeshClass, TriangleIndicesName)].Content).IsEqualTo("5 6 7");
        await Assert.That(resources[new(ButtonUid, MeshClass, "Positions")].Content).IsEqualTo("1,2,3");
        await Assert.That(resources[new(ButtonUid, MeshClass, "Normals")].Content).IsEqualTo("0,0,1 0,1,0");
        await Assert.That(resources[new(ButtonUid, "System.Windows.Shapes.Path", "Data")].Content).IsEqualTo("M0,0L1,2");
        await Assert.That(Update(bytes, resources)).IsEquivalentTo(bytes);
    }

    /// <summary>The integers of a collection may be stored in bytes, in unsigned shorts or in integers.</summary>
    /// <param name="kind">The kind of storage.</param>
    /// <param name="data">The stored integers after the count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ByteIntegers, new byte[] { 1, 2, 255 })]
    [Arguments(ShortIntegers, new byte[] { 1, 0, 0, 1, 255, 255 })]
    [Arguments(WideIntegers, new byte[] { 1, 0, 0, 0, 0, 0, 1, 0, 255, 255, 255, 255 })]
    public async Task IntegerCollectionStorageKindsAreRead(byte kind, byte[] data)
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        byte[] header = [kind, 3, 0, 0, 0];
        document.Add(BamlRecordType.PropertyCustom, [IndicesAttribute, SerializerId("XamlInt32CollectionSerializer")])
            .SetData([.. header, .. data]);

        var resources = Extract(document.EndElement().End().ToBytes(), false);

        var expected = kind switch
        {
            ByteIntegers => "1 2 255",
            ShortIntegers => "1 256 65535",
            _ => "1 65536 -1",
        };
        await Assert.That(resources[new(ButtonUid, MeshClass, TriangleIndicesName)].Content).IsEqualTo(expected);
    }

    /// <summary>A custom value whose bytes are not a value of its serializer is not offered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TruncatedCollectionIsNotOffered()
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        document.Add(BamlRecordType.PropertyCustom, [PointsAttribute, SerializerId("XamlPointCollectionSerializer")])
            .SetData(Bytes("2 0 0 0 4 1 0 0"));

        var resources = Extract(document.EndElement().End().ToBytes(), false);

        await Assert.That(resources.Contains(new(ButtonUid, PolygonClass, PointsName))).IsFalse();
    }

    /// <summary>The property of a setter is offered with its owner, and the enumeration value after it takes the type of that property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterPropertyGivesTheTypeOfTheValueThatFollows()
    {
        var bytes = SetterDocument();

        var resources = Extract(bytes, false);

        await Assert.That(resources[new(SetterUid, SetterClass, "Property")].Content).IsEqualTo("FrameworkElement.HorizontalAlignment");
        await Assert.That(resources[new(SetterUid, SetterClass, ValueName)].Content).IsEqualTo("Right");
    }

    /// <summary>While reflection discovery is off, the owner of a setter property is found only through the registered assemblies and types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task OwnerTypesAreFoundThroughTheRegistryWhenReflectionIsOff()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var bytes = SetterDocument();
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            RPF.RuntimeTypeRegistry.RegisterTypeName(typeof(FrameworkElement));
            var registered = Extract(bytes, false);

            await Assert.That(registered[new(SetterUid, SetterClass, ValueName)].Content).IsEqualTo("Right");
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A document that no resource changes is written as it was, whatever the records of its properties are.</summary>
    /// <param name="typeReference">Whether the record is a type reference and not an extension record.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task UnchangedValuesWriteTheRecordsAgain(bool typeReference)
    {
        var bytes = typeReference
            ? Single(BamlRecordType.PropertyTypeReference, [Content(), TypeId(ButtonClass)])
            : Single(BamlRecordType.PropertyWithExtension, [Content(), ExtensionId(DynamicResourceClass), 0]);

        await Assert.That(Update(bytes, Extract(bytes, true))).IsEquivalentTo(bytes);
    }

    /// <summary>A changed type extension is written as a type reference to the new type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedTypeExtensionIsWrittenAsTypeReference()
    {
        var bytes = Single(BamlRecordType.PropertyTypeReference, [Content(), TypeId(ButtonClass)]);

        var record = FindProperty(Update(bytes, Extract(bytes, true, "{x:Type Label}")));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyTypeReference);
        await Assert.That(record.Numbers[1]).IsEqualTo(TypeId(LabelClass));
    }

    /// <summary>A changed resource reference is written as the optimized extension record, with a new string when the key is new.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedResourceReferenceIsWrittenAsExtensionRecord()
    {
        var bytes = Single(BamlRecordType.PropertyWithExtension, [Content(), ExtensionId(DynamicResourceClass), 0]);

        var output = Update(bytes, Extract(bytes, true, "{StaticResource OtherKey}"));

        var record = FindProperty(output);
        var map = Map(output);
        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyWithExtension);
        await Assert.That(record.Numbers[1]).IsEqualTo(ExtensionId("System.Windows.StaticResourceExtension"));
        await Assert.That(map.GetString((short)record.Numbers[2])).IsEqualTo("OtherKey");
    }

    /// <summary>A key that is a type extension or a static extension is written with the flag of its kind.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="flags">The flag that the record carries.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{DynamicResource {x:Type Label}}", TypeValueFlag)]
    [Arguments("{DynamicResource {x:Static Brushes.Red}}", StaticValueFlag)]
    public async Task ChangedKeyThatIsAnExtensionIsWrittenWithItsFlag(string text, long flags)
    {
        var bytes = Single(BamlRecordType.PropertyWithExtension, [Content(), ExtensionId(DynamicResourceClass), 0]);

        var record = FindProperty(Update(bytes, Extract(bytes, true, text)));

        await Assert.That(record.Numbers[1]).IsEqualTo(ExtensionId(DynamicResourceClass) | flags);
    }

    /// <summary>A changed static extension is written as an extension record that names the member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedStaticExtensionNamesTheMember()
    {
        var bytes = Single(BamlRecordType.PropertyWithExtension, [Content(), ExtensionId(DynamicResourceClass), 0]);

        var record = FindProperty(Update(bytes, Extract(bytes, true, "{x:Static Brushes.Red}")));

        await Assert.That(record.Numbers[1]).IsEqualTo(ExtensionId("System.Windows.Markup.StaticExtension"));
        await Assert.That(record.Numbers[2]).IsEqualTo(MemberAttribute);
    }

    /// <summary>A value that replaces an extension and is not one is written as a string, and the escape of a brace is removed.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="expected">The string of the record.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Plain", "Plain")]
    [Arguments("{}{literal", "{literal")]
    [Arguments("{Binding Path=Name}", "{Binding Path=Name}")]
    [Arguments("{StaticResource A, B}", "{StaticResource A, B}")]
    [Arguments("{Missing}", "{Missing}")]
    public async Task ValueThatIsNotASimpleExtensionIsWrittenAsString(string text, string expected)
    {
        var bytes = Single(BamlRecordType.PropertyTypeReference, [Content(), TypeId(ButtonClass)]);

        var record = FindProperty(Update(bytes, Extract(bytes, true, text)));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.Property);
        await Assert.That(record.Value).IsEqualTo(expected);
    }

    /// <summary>A changed custom property is written as a string record that the loader converts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedCustomPropertyIsWrittenAsString()
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty("UIElement_IsEnabled"), SerializerId("BooleanConverter")])
            .SetData([0]);
        var bytes = document.EndElement().End().ToBytes();
        var resources = Extract(bytes, false);
        resources[new(ButtonUid, "System.Windows.UIElement", "IsEnabled")].Content = bool.TrueString;

        var record = FindProperty(Update(bytes, resources));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.Property);
        await Assert.That(record.Value).IsEqualTo(bool.TrueString);
    }

    /// <summary>A translation of a string property that is a markup extension is written as the record that the extension compiles to.</summary>
    /// <param name="translation">The translated value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{DynamicResource ButtonBrush}")]
    [Arguments("{StaticResource ButtonBrush}")]
    [Arguments("{x:Type Button}")]
    [Arguments("{StaticResource {x:Type Button}}")]
    [Arguments("{x:Static Brushes.Red}")]
    [Arguments("{}{Bonjour}")]
    [Arguments("Bonjour")]
    public async Task TranslationsRoundTripThroughExtraction(string translation)
    {
        var bytes = Single(BamlRecordType.Property, [Content()], "Hello");

        var output = Update(bytes, Extract(bytes, true, translation));
        var again = Extract(output, true);

        await Assert.That(again[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo(translation);
    }

    /// <summary>A translation that is a markup extension replaces the string record with the record of the extension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TranslationThatIsAMarkupExtensionIsCompiled()
    {
        var bytes = Single(BamlRecordType.Property, [Content()], "Hello");

        var record = FindProperty(Update(bytes, Extract(bytes, false, "{DynamicResource ButtonBrush}")));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyWithExtension);
        await Assert.That(record.Numbers[1]).IsEqualTo(ExtensionId(DynamicResourceClass));
    }

    /// <summary>Gets the identifier of the content property of a button.</summary>
    /// <returns>The identifier.</returns>
    private static long Content() => BamlTestDocument.KnownProperty("ContentControl_Content");

    /// <summary>Gets the identifier of a known type.</summary>
    /// <param name="fullName">The full name of the type.</param>
    /// <returns>The identifier, which is negative.</returns>
    private static long TypeId(string fullName) => BamlTestDocument.KnownType(fullName);

    /// <summary>Gets the identifier of the type of a markup extension, without the sign that marks a known type.</summary>
    /// <param name="fullName">The full name of the type.</param>
    /// <returns>The identifier.</returns>
    private static long ExtensionId(string fullName) => -BamlTestDocument.KnownType(fullName);

    /// <summary>Gets the identifier of the type of a serializer, without the sign that marks a known type.</summary>
    /// <param name="fullName">The name of the type.</param>
    /// <returns>The identifier.</returns>
    private static long SerializerId(string fullName) => ExtensionId(fullName);

    /// <summary>Adds the declaration of an attribute that a collection serializer stores.</summary>
    /// <param name="document">The document.</param>
    /// <param name="attributeId">The identifier of the attribute.</param>
    /// <param name="owner">The full name of the type that declares the property.</param>
    /// <param name="name">The name of the property.</param>
    private static void AddCollectionAttribute(BamlTestDocument document, long attributeId, string owner, string name) =>
        _ = document.Add(BamlRecordType.AttributeInfo, [attributeId, BamlTestDocument.KnownType(owner), 0], name);

    /// <summary>Creates a setter whose property is the horizontal alignment and whose value is an enumeration value.</summary>
    /// <returns>The bytes of the document.</returns>
    private static byte[] SetterDocument()
    {
        var document = Header().Element(SetterClass, SetterUid);
        document.Add(BamlRecordType.PropertyCustom, [SetterPropertyAttribute, SerializerId("System.Windows.Markup.DependencyPropertyConverter")])
            .SetData(BitConverter.GetBytes(BamlTestDocument.KnownProperty(AlignmentKnownProperty)));
        document.Add(BamlRecordType.PropertyCustom, [SetterValueAttribute, SerializerId(EnumSerializer)])
            .SetData([RightAlignment, 0, 0, 0]);
        var bytes = document.EndElement().End().ToBytes();
        return bytes;
    }

    /// <summary>Parses the bytes of a record that are written as decimal numbers separated by spaces.</summary>
    /// <param name="text">The numbers.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Bytes(string text)
    {
        var parts = text.Split(' ');
        var bytes = new byte[parts.Length];
        for (var index = 0; index < parts.Length; index++)
        {
            bytes[index] = byte.Parse(parts[index], CultureInfo.InvariantCulture);
        }

        return bytes;
    }

    /// <summary>Stores a number as a scaled integer, which is how the compiler stores a number that is not special and has up to six decimals.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The number.</param>
    private static void WriteNumber(BinaryWriter writer, double value)
    {
        if (value is 0 or 1 or -1)
        {
            writer.Write(value switch { 0 => ZeroNumber, 1 => OneNumber, _ => MinusOneNumber });
            return;
        }

        writer.Write(ScaledInteger);
        writer.Write((int)Math.Round(value * ScaleFactor));
    }

    /// <summary>Creates the data of a collection of numbers: the count and then the numbers.</summary>
    /// <param name="text">The count and the numbers of all elements, separated by spaces.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Doubles(string text)
    {
        var parts = text.Split(' ');
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);
        writer.Write(uint.Parse(parts[0], CultureInfo.InvariantCulture));
        for (var index = 1; index < parts.Length; index++)
        {
            WriteNumber(writer, double.Parse(parts[index], CultureInfo.InvariantCulture));
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Creates the data of the path "M0,0 L1,2" with the format that the compiler writes.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] PathData()
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);
        writer.Write(FilledFlag);
        WriteNumber(writer, 0);
        WriteNumber(writer, 0);
        writer.Write((byte)(LineToOp | StrokedFlag | ScaledXFlag | ScaledYFlag));
        writer.Write((int)(PathEndX * ScaleFactor));
        writer.Write((int)(PathEndY * ScaleFactor));
        writer.Write(ClosedOp);
        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Creates the packed color of a brush with its tag.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] PackedBrush()
    {
        var data = new byte[PackedBrushLength];
        data[0] = PackedBrushTag;
        _ = BitConverter.TryWriteBytes(data.AsSpan(1), BrushColor);
        return data;
    }

    /// <summary>Creates the start of a document that declares the assemblies, the namespaces and the names that the tests use.</summary>
    /// <returns>The document.</returns>
    private static BamlTestDocument Header()
    {
        var document = new BamlTestDocument().Start();
        _ = document.Add(BamlRecordType.AssemblyInfo, [FrameworkAssembly], typeof(Button).Assembly.FullName!);
        _ = document.Add(BamlRecordType.AssemblyInfo, [CoreAssembly], typeof(Brush).Assembly.FullName!);
        _ = document.Add(BamlRecordType.TypeInfo, [0, CoreAssembly], "System.Windows.Media.Brushes");
        _ = document.Add(BamlRecordType.AttributeInfo, [MemberAttribute, 0, 0], "Red");
        _ = document.Add(BamlRecordType.AttributeInfo, [SetterPropertyAttribute, BamlTestDocument.KnownType(SetterClass), 0], "Property");
        _ = document.Add(BamlRecordType.AttributeInfo, [SetterValueAttribute, BamlTestDocument.KnownType(SetterClass), 0], ValueName);
        AddCollectionAttribute(document, PointsAttribute, PolygonClass, PointsName);
        AddCollectionAttribute(document, DataAttribute, "System.Windows.Shapes.Path", "Data");
        AddCollectionAttribute(document, IndicesAttribute, MeshClass, TriangleIndicesName);
        AddCollectionAttribute(document, PositionsAttribute, MeshClass, "Positions");
        AddCollectionAttribute(document, NormalsAttribute, MeshClass, "Normals");
        _ = document.Add(BamlRecordType.StringInfo, [0], ResourceKey);
        document.Add(BamlRecordType.XmlnsProperty, [], string.Empty, PresentationNamespace).SetIds([(short)FrameworkAssembly, (short)CoreAssembly]);
        document.Add(BamlRecordType.XmlnsProperty, [], "x", DefinitionNamespace).SetIds([]);
        return document;
    }

    /// <summary>Creates a document that has one button whose content is a property record.</summary>
    /// <param name="type">The type of the record.</param>
    /// <param name="numbers">The numeric fields of the record.</param>
    /// <param name="strings">The string fields of the record.</param>
    /// <returns>The bytes of the document.</returns>
    private static byte[] Single(BamlRecordType type, long[] numbers, params string[] strings)
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        _ = document.Add(type, numbers, strings);
        return document.EndElement().End().ToBytes();
    }

    /// <summary>Extracts the resources of a document.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <param name="readable">Whether a comment declares the content of the button readable.</param>
    /// <param name="translation">The content to set on the resource of the button, or null to leave it.</param>
    /// <returns>The resources.</returns>
    private static BamlLocalizationDictionary Extract(byte[] bytes, bool readable, string? translation = null)
    {
        using MemoryStream stream = new(bytes);
        using StringReader comments = new(ReadableComments);
        var resources = new BamlLocalizer(stream, null, readable ? comments : null).ExtractResources();
        if (translation is not null)
        {
            resources[new(ButtonUid, ContentOwner, ContentProperty)].Content = translation;
        }

        return resources;
    }

    /// <summary>Writes the localized BAML of a document.</summary>
    /// <param name="bytes">The BAML of the document.</param>
    /// <param name="resources">The localized resources.</param>
    /// <returns>The BAML.</returns>
    private static byte[] Update(byte[] bytes, BamlLocalizationDictionary resources)
    {
        using MemoryStream stream = new(bytes);
        using StringReader comments = new(ReadableComments);
        var localizer = new BamlLocalizer(stream, null, comments);
        _ = localizer.ExtractResources();
        using MemoryStream output = new();
        localizer.UpdateBaml(output, resources);
        return output.ToArray();
    }

    /// <summary>Finds the last property record of the document that is not a Localization property.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>The record.</returns>
    private static BamlRecord FindProperty(byte[] bytes)
    {
        var records = BamlRecordParser.Parse(bytes).Records;
        for (var index = records.Count - 1; index >= 0; index--)
        {
            if (records[index].Type is BamlRecordType.Property or BamlRecordType.PropertyTypeReference or BamlRecordType.PropertyWithExtension
                or BamlRecordType.PropertyCustom)
            {
                return records[index];
            }
        }

        throw new InvalidOperationException("The document has no property record.");
    }

    /// <summary>Loads the map table records of a document.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>The map table.</returns>
    private static BamlMapTable Map(byte[] bytes)
    {
        BamlMapTable map = new();
        foreach (var record in BamlRecordParser.Parse(bytes).Records)
        {
            map.Load(record);
        }

        return map;
    }
}
