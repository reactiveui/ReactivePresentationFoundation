// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup.Localizer;

namespace RPF.Baml.Tests;

/// <summary>
/// Checks the records that WPF's BAML writer writes for a changed property that has a converter (<c>PropertyWithConverter</c>), for the
/// types that have a serializer (<c>TypeInfoWithSerializer</c>), for the system resource keys, and for an owner type that cannot be loaded.
/// The expected records follow <c>BamlMapTable.GetCustomSerializerOrConverter</c>, <c>BamlMapTable.AddTypeInfoMap</c> and
/// <c>SystemResourceKey.GetBamlIdBasedOnSystemResourceKeyId</c> of dotnet/wpf v11.0.0.
/// </summary>
public sealed partial class BamlLocalizerPropertyRecordTests
{
    /// <summary>The full name of the framework element, which declares most of the properties of the tests.</summary>
    private const string FrameworkElementOwner = "System.Windows.FrameworkElement";

    /// <summary>The name of the converter of strings.</summary>
    private const string StringConverterName = "StringConverter";

    /// <summary>The name of the converter of property paths.</summary>
    private const string PathConverter = "System.Windows.PropertyPathConverter";

    /// <summary>The full name of the test extension that has properties with converters.</summary>
    private const string ConvertedExtensionName = "RPF.Baml.Tests.BamlTestConvertedExtension";

    /// <summary>The full name of the template of the tests.</summary>
    private const string TemplateTypeName = "RPF.Baml.Tests.BamlTestTemplate";

    /// <summary>The full name of the static extension.</summary>
    private const string StaticExtensionClass = "System.Windows.Markup.StaticExtension";

    /// <summary>The full name of the static resource extension.</summary>
    private const string StaticResourceClass = "System.Windows.StaticResourceExtension";

    /// <summary>The full name of a type that the assembly of the tests does not define.</summary>
    private const string MissingTypeName = "RPF.Baml.Tests.Missing";

    /// <summary>The translated property on the missing owner type.</summary>
    private const string MissingOwnerProperty = "Title";

    /// <summary>The start of the line of the type reference that is written for the content of the button.</summary>
    private const string TypeReferenceStart = "PropertyTypeReference System.Windows.Controls.ContentControl.Content = ";

    /// <summary>The identifier of the type of a document that the tests of a missing owner declare.</summary>
    private const long MissingOwnerType = 1;

    /// <summary>The identifier of the attribute of a document that the tests of a missing owner declare.</summary>
    private const long MissingOwnerAttribute = 8;

    /// <summary>The flag that marks a type that is not public in the assembly field of a type record.</summary>
    private const long InternalTypeFlag = 0x1000;

    /// <summary>The full name of the assembly of a library that does not exist.</summary>
    private const string MissingAssembly = "Contoso.Missing, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

    /// <summary>The identifier of the system resource key ActiveBorderBrushKey.</summary>
    private const long ActiveBorderBrushKeyId = -1;

    /// <summary>A changed value of a property is written as the converter record that WPF's writer chooses for the property.</summary>
    /// <param name="known">The known property of the record.</param>
    /// <param name="owner">The full name of the type that declares the property, as the key of the resource names it.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="original">The value of the document.</param>
    /// <param name="translation">The changed value.</param>
    /// <param name="converter">The name of the converter that WPF writes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ContentControl_Content", ContentOwner, ContentProperty, OriginalContent, "World", StringConverterName)]
    [Arguments("FrameworkElement_Name", FrameworkElementOwner, "Name", "first", "second", StringConverterName)]
    [Arguments("FrameworkElement_Width", FrameworkElementOwner, "Width", "10", "12.5", "System.Windows.LengthConverter")]
    [Arguments("Control_FontSize", "System.Windows.Controls.Control", "FontSize", "10", "14", "System.Windows.FontSizeConverter")]
    [Arguments("Grid_Row", "System.Windows.Controls.Grid", "Row", "0", "2", "Int32Converter")]
    [Arguments("UIElement_Visibility", "System.Windows.UIElement", "Visibility", "Visible", "Hidden", "EnumConverter")]
    public async Task ChangedPropertyIsWrittenWithTheConverterThatWpfChooses(
        string known,
        string owner,
        string name,
        string original,
        string translation,
        string converter)
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        _ = document.Add(BamlRecordType.Property, [BamlTestDocument.KnownProperty(known)], original);
        var bytes = document.EndElement().End().ToBytes();

        var updated = UpdateProperty(bytes, new(ButtonUid, owner, name), translation);

        await Assert.That(Describe(updated)).IsEquivalentTo([ConverterLine(owner, name, translation, converter)]);
        await Assert.That(FindProperty(updated).Numbers[0]).IsEqualTo(BamlTestDocument.KnownProperty(known));
    }

    /// <summary>A value that is not changed keeps the record of the document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnchangedPropertyKeepsItsRecord()
    {
        var bytes = Single(BamlRecordType.Property, [Content()], OriginalContent);

        await Assert.That(Update(bytes, Extract(bytes, false))).IsEquivalentTo(bytes);
    }

    /// <summary>A record that already has a converter keeps its attribute and gets the converter of WPF for the changed value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangedConverterRecordIsWrittenAgain()
    {
        var bytes = Single(BamlRecordType.PropertyWithConverter, [Content(), TypeId(StringConverterName)], OriginalContent);

        var updated = Update(bytes, Extract(bytes, false, "World"));

        await Assert.That(Describe(updated)).IsEquivalentTo([ConverterLine(ContentOwner, ContentProperty, "World", StringConverterName)]);
    }

    /// <summary>A property of a type that is not part of the framework is converted with the converter of its attribute or of its type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertiesOfAnExtensionOfTheTestsHaveTheConvertersOfTheirTypes()
    {
        var shape = Compile("{t:BamlTestConverted Value=x, Count=3, Size=1.5}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine(ConvertedExtensionName),
                ConverterLine(ConvertedExtensionName, "Value", "x", "RPF.Baml.Tests.BamlTestValueConverter"),
                ConverterLine(ConvertedExtensionName, "Count", "3", "Int32Converter"),
                ConverterLine(ConvertedExtensionName, "Size", "1.5", "DoubleConverter"),
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>A converter that is not a known type is declared with type records, in the assembly that defines it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterThatIsNotKnownIsDeclaredInTheMapTable()
    {
        var bytes = ExtensionDocument();
        var updated = Update(bytes, Extract(bytes, false, "{t:BamlTestConverted Value=x}"));

        var converters = 0;
        foreach (var record in BamlRecordParser.Parse(updated).Records)
        {
            if (record.Type == BamlRecordType.TypeInfo && record.Value == "RPF.Baml.Tests.BamlTestValueConverter")
            {
                converters++;
                await Assert.That(record.Numbers[1]).IsEqualTo(TestAssembly);
            }
        }

        await Assert.That(converters).IsEqualTo(1);
    }

    /// <summary>The value of a setter is converted by the converter of the dependency property that the setter names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterValueIsConvertedByTheConverterOfTheDependencyProperty()
    {
        var document = Header().Element(SetterClass, SetterUid);
        document.Add(BamlRecordType.PropertyCustom, [SetterPropertyAttribute, SerializerId("System.Windows.Markup.DependencyPropertyConverter")])
            .SetData(BitConverter.GetBytes(BamlTestDocument.KnownProperty("FrameworkElement_Width")));
        _ = document.Add(BamlRecordType.Property, [SetterValueAttribute], "10");
        var bytes = document.EndElement().End().ToBytes();

        var records = PropertyRecords(UpdateResource(bytes, SetterValueKey, "20"));

        await Assert.That(records.Count).IsEqualTo(SetterCustomRecords);
        await Assert.That(records[1].Type).IsEqualTo(BamlRecordType.PropertyWithConverter);
        await Assert.That(records[1].Numbers[0]).IsEqualTo(SetterValueAttribute);
        await Assert.That(records[1].Numbers[1]).IsEqualTo(TypeId("System.Windows.LengthConverter"));
        await Assert.That(records[1].Value).IsEqualTo("20");
    }

    /// <summary>A type that WPF's type mapper gives a serializer is declared with the record that names the serializer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateTypeIsDeclaredWithItsSerializer()
    {
        var bytes = ExtensionDocument();
        var updated = Update(bytes, Extract(bytes, false, "{x:Type t:BamlTestTemplate}"));

        var record = FindTypeSerializerInfo(updated, TemplateTypeName);

        await Assert.That(record.Numbers[1]).IsEqualTo(TestAssembly);
        await Assert.That(record.Numbers[2]).IsEqualTo(TypeId("XamlTemplateSerializer"));
        await Assert.That(Describe(updated)).IsEquivalentTo([TypeReferenceStart + TemplateTypeName]);
    }

    /// <summary>A type that is not public is flagged in the assembly field of its record.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeThatIsNotPublicIsFlagged()
    {
        var bytes = ExtensionDocument();
        var updated = Update(bytes, Extract(bytes, false, "{x:Type t:BamlTestInternalTemplate}"));
        BamlTestInternalTemplate template = new();

        var record = FindTypeSerializerInfo(updated, "RPF.Baml.Tests.BamlTestInternalTemplate");

        await Assert.That(template.GetType().IsNotPublic).IsTrue();
        await Assert.That(record.Numbers[1]).IsEqualTo(TestAssembly | InternalTypeFlag);
    }

    /// <summary>A type that has no serializer is declared with the record of a plain type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeWithoutSerializerIsDeclaredWithATypeRecord()
    {
        var bytes = ExtensionDocument();
        var updated = Update(bytes, Extract(bytes, false, "{x:Type t:BamlTestPlainType}"));

        var records = BamlRecordParser.Parse(updated).Records;
        var plain = 0;
        var serialized = 0;
        foreach (var record in records)
        {
            plain += record.Type == BamlRecordType.TypeInfo && record.Value == "RPF.Baml.Tests.BamlTestPlainType" ? 1 : 0;
            serialized += record.Type == BamlRecordType.TypeSerializerInfo ? 1 : 0;
        }

        await Assert.That(plain).IsEqualTo(1);
        await Assert.That(serialized).IsEqualTo(0);
    }

    /// <summary>A reference to a system resource is written with the identifier that WPF's writer gives the key or the value.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="extension">The full name of the extension of the record.</param>
    /// <param name="flags">The flags of the extension field.</param>
    /// <param name="valueId">The identifier that WPF writes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{x:Static SystemColors.ActiveBorderBrushKey}", StaticExtensionClass, 0L, ActiveBorderBrushKeyId)]
    [Arguments("{x:Static SystemColors.ActiveBorderBrush}", StaticExtensionClass, 0L, -(SystemResourceKeyEnd + 1L))]
    [Arguments("{x:Static SystemFonts.CaptionFontSizeKey}", StaticExtensionClass, 0L, -63L)]
    [Arguments("{x:Static SystemParameters.ThinHorizontalBorderHeightKey}", StaticExtensionClass, 0L, -95L)]
    [Arguments("{x:Static MenuItem.SeparatorStyleKey}", StaticExtensionClass, 0L, -219L)]
    [Arguments("{x:Static ToolBar.ButtonStyleKey}", StaticExtensionClass, 0L, -224L)]
    [Arguments("{x:Static SystemColors.InactiveSelectionHighlightBrushKey}", StaticExtensionClass, 0L, -((2L * SystemResourceKeyEnd) + 1L))]
    [Arguments("{DynamicResource {x:Static SystemColors.ActiveBorderBrushKey}}", DynamicResourceClass, StaticValueFlag, ActiveBorderBrushKeyId)]
    [Arguments("{StaticResource {x:Static SystemColors.ActiveBorderBrushKey}}", StaticResourceClass, StaticValueFlag, ActiveBorderBrushKeyId)]
    public async Task SystemResourceReferenceIsWrittenWithTheIdentifierOfTheKey(string text, string extension, long flags, long valueId)
    {
        var bytes = ExtensionDocument();

        var record = FindProperty(Update(bytes, Extract(bytes, false, text)));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyWithExtension);
        await Assert.That(record.Numbers[1]).IsEqualTo(ExtensionId(extension) | flags);
        await Assert.That(record.Numbers[2]).IsEqualTo(valueId);
    }

    /// <summary>A static member that is not a system resource key is written as an attribute.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticMemberThatIsNoSystemResourceIsWrittenAsAnAttribute()
    {
        var bytes = ExtensionDocument();

        var record = FindProperty(Update(bytes, Extract(bytes, false, "{x:Static Brushes.Red}")));

        await Assert.That(record.Numbers[2]).IsEqualTo(MemberAttribute);
    }

    /// <summary>WPF 11 writes framework assembly records for a compiled button even without custom elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkAssemblyRecordsFromWpf11ResolveDuringConstruction()
    {
        const int windowsBaseId = 2;
        const int xamlId = 3;
        const string presentationIdentity = ", Version=11.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
        var document = new BamlTestDocument().Start();
        _ = document.Add(BamlRecordType.AssemblyInfo, [0], $"PresentationCore{presentationIdentity}");
        _ = document.Add(BamlRecordType.AssemblyInfo, [1], $"PresentationFramework{presentationIdentity}");
        _ = document.Add(BamlRecordType.AssemblyInfo, [windowsBaseId], $"WindowsBase{presentationIdentity}");
        _ = document.Add(BamlRecordType.AssemblyInfo, [xamlId], "System.Xaml, Version=11.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
        var bytes = document.Element(ButtonClass, ButtonUid).Property("ContentControl_Content", OriginalContent).EndElement().End().ToBytes();
        await using MemoryStream stream = new(bytes);

        var resources = new BamlLocalizer(stream).ExtractResources();

        await Assert.That(resources[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo(OriginalContent);
    }

    /// <summary>WPF resolves assembly records during construction even when no type uses the assembly.</summary>
    /// <param name="used">Whether an element uses the missing assembly.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task MissingAssemblyFailsDuringConstruction(bool used)
    {
        byte[] bytes;
        if (used)
        {
            bytes = MissingOwnerDocument(MissingAssembly, "Contoso.Missing.Widget");
        }
        else
        {
            var document = new BamlTestDocument().Start();
            _ = document.Add(BamlRecordType.AssemblyInfo, [0], MissingAssembly);
            bytes = document.Element("System.Windows.Controls.Button", ButtonUid).EndElement().End().ToBytes();
        }

        await using MemoryStream stream = new(bytes);

        var exception = await Assert.That(() => new BamlLocalizer(stream)).Throws<FileNotFoundException>();

        await Assert.That(exception!.FileName).IsEqualTo(MissingAssembly);
    }

    /// <summary>An owner type that its assembly does not define leaves the declaring type of the writer empty, which fails for a compiled extension.</summary>
    /// <param name="text">The changed value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{Binding Path=Name}")]
    [Arguments("{x:Null}")]
    public async Task OwnerThatItsAssemblyDoesNotDefineFailsForACompiledExtension(string text)
    {
        var bytes = MissingOwnerDocument(typeof(BamlTestPairExtension).Assembly.FullName!, MissingTypeName);

        await Assert.That(() => UpdateMissingOwner(bytes, MissingTypeName, text)).Throws<NullReferenceException>();
    }

    /// <summary>An owner type that its assembly does not define still gets the simple extensions, which do not need the declaring type.</summary>
    /// <param name="text">The changed value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{StaticResource Foo}")]
    [Arguments("{DynamicResource Foo}")]
    [Arguments("{x:Static Brushes.Red}")]
    public async Task OwnerThatItsAssemblyDoesNotDefineKeepsTheSimpleExtensions(string text)
    {
        var bytes = MissingOwnerDocument(typeof(BamlTestPairExtension).Assembly.FullName!, MissingTypeName);

        var updated = UpdateMissingOwner(bytes, MissingTypeName, text);

        await Assert.That(FindProperty(updated).Type).IsEqualTo(BamlRecordType.PropertyWithExtension);
    }

    /// <summary>WPF 11 retains a plain string when the assembly loads but lacks the owner type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingTypeInLoadedAssemblyRetainsPlainText()
    {
        var bytes = MissingOwnerDocument(typeof(BamlTestPairExtension).Assembly.FullName!, MissingTypeName);
        var updated = UpdateMissingOwner(bytes, MissingTypeName, "Bonjour");

        await Assert.That(FindProperty(updated).Type).IsEqualTo(BamlRecordType.Property);
        await using MemoryStream stream = new(updated);
        var resources = new BamlLocalizer(stream).ExtractResources();
        var key = new BamlLocalizableResourceKey(ButtonUid, MissingTypeName, MissingOwnerProperty);
        await Assert.That(resources[key].Content).IsEqualTo("Bonjour");
    }

    /// <summary>Describes the line of a property with a converter.</summary>
    /// <param name="owner">The full name of the owner type.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    /// <param name="converter">The name of the converter type.</param>
    /// <returns>The line.</returns>
    private static string ConverterLine(string owner, string name, string value, string converter) => $"PropertyWithConverter {owner}.{name} = {value} [{converter}]";

    /// <summary>Applies a translation to a property that the comments declare readable.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <param name="key">The key of the resource.</param>
    /// <param name="translation">The translation.</param>
    /// <returns>The localized BAML.</returns>
    private static byte[] UpdateProperty(byte[] bytes, BamlLocalizableResourceKey key, string translation)
    {
        using MemoryStream stream = new(bytes);
        using StringReader comments = new(
            string.Create(
                CultureInfo.InvariantCulture,
                $"<LocalizableAssembly><LocalizationDirectives Uid=\"{ButtonUid}\" Attributes=\"{key.PropertyName}(Readable)\"/></LocalizableAssembly>"));
        var localizer = new BamlLocalizer(stream, null, comments);
        var resources = localizer.ExtractResources();
        resources[key].Content = translation;
        using MemoryStream output = new();
        localizer.UpdateBaml(output, resources);
        return output.ToArray();
    }

    /// <summary>Finds the record that declares a type with a serializer.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <param name="typeName">The full name of the type.</param>
    /// <returns>The record.</returns>
    private static BamlRecord FindTypeSerializerInfo(byte[] bytes, string typeName)
    {
        foreach (var record in BamlRecordParser.Parse(bytes).Records)
        {
            if (record.Type == BamlRecordType.TypeSerializerInfo && record.Value == typeName)
            {
                return record;
            }
        }

        throw new InvalidOperationException($"The document has no TypeSerializerInfo record for {typeName}.");
    }

    /// <summary>Creates a document that has an element of a type that the assembly of the stream may not define, with a string property.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type.</param>
    /// <param name="typeName">The full name of the type.</param>
    /// <returns>The bytes of the document.</returns>
    private static byte[] MissingOwnerDocument(string assemblyName, string typeName)
    {
        var document = Header();
        _ = document.Add(BamlRecordType.AssemblyInfo, [TestAssembly], assemblyName);
        _ = document.Add(BamlRecordType.TypeInfo, [MissingOwnerType, TestAssembly], typeName);
        _ = document.Add(BamlRecordType.AttributeInfo, [MissingOwnerAttribute, MissingOwnerType, 0], MissingOwnerProperty);
        _ = document.Add(BamlRecordType.ElementStart, [MissingOwnerType, 0]);
        _ = document.Add(BamlRecordType.DefAttribute, [BamlMapTable.UidStringId], ButtonUid);
        _ = document.Add(BamlRecordType.Property, [MissingOwnerAttribute], OriginalContent);
        return document.EndElement().End().ToBytes();
    }

    /// <summary>Changes the title of the element of <see cref="MissingOwnerDocument"/>.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <param name="owner">The full name of the type of the element.</param>
    /// <param name="text">The changed value.</param>
    /// <returns>The localized BAML.</returns>
    private static byte[] UpdateMissingOwner(byte[] bytes, string owner, string text) => UpdateProperty(bytes, new(ButtonUid, owner, MissingOwnerProperty), text);
}
