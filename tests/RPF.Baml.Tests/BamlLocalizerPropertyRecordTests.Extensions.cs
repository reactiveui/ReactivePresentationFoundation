// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Markup;
using System.Windows.Markup.Localizer;

namespace RPF.Baml.Tests;

/// <summary>
/// Checks that a changed value that is a markup extension is compiled to the records that WPF's BAML writer writes for it, and that a
/// value that WPF refuses is refused. The expected records follow MarkupExtensionParser, BamlWriter and BamlRecordWriter of dotnet/wpf v11.0.0.
/// </summary>
public sealed partial class BamlLocalizerPropertyRecordTests
{
    /// <summary>The XML namespace that maps the test extensions.</summary>
    private const string TestNamespace = "clr-namespace:RPF.Baml.Tests;assembly=RPF.Baml.Tests";

    /// <summary>The identifier of the assembly of the tests in the stream.</summary>
    private const long TestAssembly = 2;

    /// <summary>The value of the name of the button that the document with a name has.</summary>
    private const string OtherName = "Other";

    /// <summary>The value of the content of the button, which the changed values replace.</summary>
    private const string OriginalContent = "Hello";

    /// <summary>The full name of the record of the content property that the compiled extensions are written under.</summary>
    private const string ContentStart = "PropertyComplexStart System.Windows.Controls.ContentControl.Content";

    /// <summary>The full name of the binding.</summary>
    private const string BindingName = "System.Windows.Data.Binding";

    /// <summary>The full name of the test extension of two arguments.</summary>
    private const string PairName = "RPF.Baml.Tests.BamlTestPairExtension";

    /// <summary>The full name of the null extension.</summary>
    private const string NullName = "System.Windows.Markup.NullExtension";

    /// <summary>The end of the complex property that holds an extension.</summary>
    private const string ComplexEnd = "PropertyComplexEnd";

    /// <summary>The records that start the constructor arguments.</summary>
    private const string ConstructorStart = "ConstructorParametersStart";

    /// <summary>The records that end the constructor arguments.</summary>
    private const string ConstructorEnd = "ConstructorParametersEnd";

    /// <summary>The end of an element.</summary>
    private const string ElementEnd = "ElementEnd";

    /// <summary>The text that WPF appends to the message of an error of the markup extension parser.</summary>
    private const string ParserPosition = " Line '0' Position '0'.";

    /// <summary>The text that WPF appends to the message of an error of its type mapper.</summary>
    private const string MapperSuffix = "  ";

    /// <summary>The mask of the extension identifier of a record.</summary>
    private const long ExtensionMask = 0x0FFF;

    /// <summary>The number of records at the end of the description that end the button and the document.</summary>
    private const int EndingRecordCount = 2;

    /// <summary>The record that a static resource with the key Foo is written as, in a property of the binding.</summary>
    private const string BindingSource = "System.Windows.Data.Binding.Source";

    /// <summary>The start of the description of a property of the content of the button that has an extension value.</summary>
    private const string ContentExtension = "PropertyWithExtension System.Windows.Controls.ContentControl.Content = System.Windows";

    /// <summary>The start of the description of a property of the binding that has an extension value.</summary>
    private const string SourceExtension = $"PropertyWithExtension {BindingSource} = System.Windows";

    /// <summary>The description of a template binding to the background of a control, written for the content of the button.</summary>
    private const string TemplateBackground = $"{ContentExtension}.TemplateBindingExtension member System.Windows.Controls.Control.Background";

    /// <summary>The message of the exception for an extension that is not closed.</summary>
    private const string NotClosed = $"Markup extension expressions must end with '}}'.{ParserPosition}";

    /// <summary>The message of the exception for text after the extension.</summary>
    private const string Trailing = $"' trailing' text is not valid after the closing '}}' of a markup extension expression.{ParserPosition}";

    /// <summary>The message of the exception for a name that is set twice.</summary>
    private const string Duplicate = $"'Path' property is already set on this markup extension and cannot be duplicated.{ParserPosition}";

    /// <summary>The message of the exception for a name that has no value.</summary>
    private const string NoValue =
        $"Name/value pairs in markup extensions must have the format 'Name = Value' with each pair separated by a comma. ' Path=Name, Mode}}' does not follow this format.{ParserPosition}";

    /// <summary>The message of the exception for a property that the extension does not have.</summary>
    private const string UnknownProperty =
        $"Unrecognized property 'Foo' for type 'System.Windows.Data.Binding' found while parsing markup extension.{ParserPosition}";

    /// <summary>The end of a message about a delimiter before the first argument.</summary>
    private const string FirstDelimiterRule =
        "Markup extensions require only spaces between the markup extension name and the first parameter. A comma or equal sign is not allowed before the first parameter.";

    /// <summary>The message of the exception for a delimiter before the first argument.</summary>
    private const string FirstDelimiter = $"Arguments ' ,Path=Name}}' are not valid. {FirstDelimiterRule}{ParserPosition}";

    /// <summary>The end of a message about a delimiter that is not where it belongs.</summary>
    private const string DelimiterRule =
        "Markup extensions require one equal sign between name and value, and one comma between constructor parameters and name/value pairs.";

    /// <summary>The message of the exception for two delimiters in a row.</summary>
    private const string DoubleDelimiter = $"Arguments ' Path=A,, Mode=TwoWay}}' are not valid. {DelimiterRule}{ParserPosition}";

    /// <summary>The message of the exception for a quote in a name.</summary>
    private const string QuoteInName = $"Names and Values in a markup extension cannot contain quotes. ' Path=x'y'}}' markup extension arguments are not valid.{ParserPosition}";

    /// <summary>The message of the exception for a type that is not an extension, in the presentation namespace.</summary>
    private const string ButtonNotExtension =
        $"'{{Button}}' is not a valid markup extension expression. Cannot resolve 'Button' in namespace '{PresentationNamespace}'. 'Button' must be subclass of MarkupExtension.{ParserPosition}";

    /// <summary>The end of the message about a type that is not an extension.</summary>
    private const string MustBeExtension = "'BamlTestPlainType' must be subclass of MarkupExtension.";

    /// <summary>The message of the exception for a type that is not an extension, in the namespace of the tests.</summary>
    private const string PlainNotExtension =
        $"'{{t:BamlTestPlainType}}' is not a valid markup extension expression. Cannot resolve 'BamlTestPlainType' in namespace '{TestNamespace}'. {MustBeExtension}{ParserPosition}";

    /// <summary>A value that names a property and its binding mode compiles to a binding element that has these properties.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedParametersAreWrittenAsProperties()
    {
        var shape = Compile("{Binding Path=Name, Mode=TwoWay}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine(BindingName),
                ConverterLine(BindingName, nameof(System.Windows.Data.Binding.Path), "Name", PathConverter),
                ConverterLine(BindingName, "Mode", "TwoWay", EnumSerializer),
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>A positional argument is a text in the constructor section.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PositionalArgumentIsAConstructorParameter()
    {
        var shape = Compile("{Binding Name}");

        await Assert.That(shape).IsEquivalentTo(
            [ContentStart, ElementLine(BindingName), ConstructorStart, TextLine("Name"), ConstructorEnd, ElementEnd, ComplexEnd]);
    }

    /// <summary>The first named value ends the constructor section.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PositionalArgumentCanBeFollowedByNamedParameters()
    {
        var shape = Compile("{Binding Name, Mode=TwoWay}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine(BindingName),
                ConstructorStart,
                TextLine("Name"),
                ConstructorEnd,
                ConverterLine(BindingName, "Mode", "TwoWay", EnumSerializer),
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>
    /// Every positional argument is a text of the constructor section, as many as there are. The localizer removes one level of escapes
    /// from a value before the extension is read, so an escaped comma has a doubled backslash.
    /// </summary>
    /// <param name="text">The changed value.</param>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{t:BamlTestPair a, b}", "a", "b")]
    [Arguments("{t:BamlTestPair 'a, b' , \"c\"}", "a, b", "c")]
    [Arguments("{t:BamlTestPair [x, y], b}", "[x, y]", "b")]
    [Arguments("{t:BamlTestPair a\\\\, b, c}", "a, b", "c")]
    [Arguments("{StaticResource A, B}", "A", "B")]
    public async Task SeveralPositionalArgumentsAreSeveralTexts(string text, string first, string second)
    {
        var shape = Compile(text);

        await Assert.That(shape[2]).IsEqualTo(ConstructorStart);
        await Assert.That(shape[3]).IsEqualTo(TextLine(first));
        await Assert.That(shape[4]).IsEqualTo(TextLine(second));
        await Assert.That(shape[5]).IsEqualTo(ConstructorEnd);
    }

    /// <summary>A quoted value keeps its commas, and the escape of a brace in it is removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedValueOfANamedParameterIsOneValue()
    {
        var shape = Compile("{t:BamlTestPair Second='A, B', Indexed=\"{}{0}\"}");

        await Assert.That(shape).Contains(ConverterLine(PairName, "Second", "A, B", StringConverterName));
        await Assert.That(shape).Contains(ConverterLine(PairName, "Indexed", "{0}", StringConverterName));
    }

    /// <summary>The bracket characters of a property keep its commas.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BracketCharactersKeepTheCommasOfANamedValue()
    {
        var shape = Compile("{t:BamlTestPair a, b, Indexed=[1, 2]}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine(PairName),
                ConstructorStart,
                TextLine("a"),
                TextLine("b"),
                ConstructorEnd,
                ConverterLine(PairName, "Indexed", "[1, 2]", StringConverterName),
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>A property of an extension whose type has a binary form is written in that form.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BooleanPropertyOfAnExtensionIsWrittenAsCustomRecord()
    {
        var shape = Compile("{t:BamlTestPair Flag=True}");

        await Assert.That(shape).IsEquivalentTo(
            [ContentStart, ElementLine(PairName), $"PropertyCustom {PairName}.Flag [1]", ElementEnd, ComplexEnd]);
    }

    /// <summary>A nested extension that has a single argument is written as the optimized property record.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="expected">The record of the property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{Binding Source={StaticResource Foo}}", $"{SourceExtension}.StaticResourceExtension string Foo")]
    [Arguments("{Binding Source={DynamicResource Foo}}", $"{SourceExtension}.DynamicResourceExtension string Foo")]
    [Arguments("{Binding Source={x:Type Button}}", $"PropertyTypeReference {BindingSource} = System.Windows.Controls.Button")]
    [Arguments("{Binding Source={StaticResource {x:Type Button}}}", $"{SourceExtension}.StaticResourceExtension type System.Windows.Controls.Button")]
    public async Task NestedOptimizedExtensionIsWrittenAsOnePropertyRecord(string text, string expected)
    {
        var shape = Compile(text);

        await Assert.That(shape).IsEquivalentTo([ContentStart, ElementLine(BindingName), expected, ElementEnd, ComplexEnd]);
    }

    /// <summary>A nested extension that is not optimized is a complex property of the extension that holds it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedExtensionIsAComplexPropertyOfTheOuterExtension()
    {
        var shape = Compile("{Binding RelativeSource={RelativeSource Mode=FindAncestor, AncestorType={x:Type Grid}}}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine(BindingName),
                $"PropertyComplexStart {BindingName}.RelativeSource",
                ElementLine("System.Windows.Data.RelativeSource"),
                ConverterLine("System.Windows.Data.RelativeSource", "Mode", "FindAncestor", EnumSerializer),
                "PropertyTypeReference System.Windows.Data.RelativeSource.AncestorType = System.Windows.Controls.Grid",
                ElementEnd,
                ComplexEnd,
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>A nested extension that is a constructor argument is an element in the constructor section.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedExtensionInAConstructorSectionIsAnElement()
    {
        var shape = Compile("{t:BamlTestPair {x:Null}, b}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine(PairName),
                ConstructorStart,
                ElementLine(NullName),
                ElementEnd,
                TextLine("b"),
                ConstructorEnd,
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>An extension without arguments is an element without anything in it.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="typeName">The full name of the type of the element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{x:Null}", NullName)]
    [Arguments("{Binding}", BindingName)]
    [Arguments("{  Binding  }", BindingName)]
    [Arguments("{x:NullExtension}", NullName)]
    public async Task ExtensionWithoutArgumentsIsAnEmptyElement(string text, string typeName)
    {
        var shape = Compile(text);

        await Assert.That(shape).IsEquivalentTo([ContentStart, ElementLine(typeName), ElementEnd, ComplexEnd]);
    }

    /// <summary>An array extension takes the type of its elements as a type reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrayExtensionNamesItsType()
    {
        var shape = Compile("{x:Array Type={x:Type Button}}");

        await Assert.That(shape).IsEquivalentTo(
            [
                ContentStart,
                ElementLine("System.Windows.Markup.ArrayExtension"),
                "PropertyTypeReference System.Windows.Markup.ArrayExtension.Type = System.Windows.Controls.Button",
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>A template binding names a dependency property by its owner; the optimized forms with a named parameter are written as one record.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="expected">The record of the property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{TemplateBinding Control.Background}", TemplateBackground)]
    [Arguments("{TemplateBinding Property=Control.Background}", TemplateBackground)]
    [Arguments("{StaticResource ResourceKey=OtherKey}", $"{ContentExtension}.StaticResourceExtension string OtherKey")]
    [Arguments("{DynamicResource ResourceKey={x:Type Button}}", $"{ContentExtension}.DynamicResourceExtension type System.Windows.Controls.Button")]
    [Arguments("{x:Static Member=Brushes.Red}", $"{ContentExtension}.Markup.StaticExtension member System.Windows.Media.Brushes.Red")]
    [Arguments("{x:Type TypeName=Label}", "PropertyTypeReference System.Windows.Controls.ContentControl.Content = System.Windows.Controls.Label")]
    public async Task OptimizedFormsWithANamedParameterAreWrittenAsOneRecord(string text, string expected)
    {
        var shape = Compile(text);

        await Assert.That(shape).IsEquivalentTo([expected]);
    }

    /// <summary>An extension that WPF buffers is written after the plain properties of the element, which WPF writes at once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComplexExtensionIsWrittenAfterThePropertiesOfTheElement()
    {
        var bytes = ButtonWithName();

        var shape = Describe(Update(bytes, Extract(bytes, false, "{Binding Name}")));

        await Assert.That(shape).IsEquivalentTo(
            [
                PropertyLine("System.Windows.FrameworkElement", "Name", OtherName),
                ContentStart,
                ElementLine(BindingName),
                ConstructorStart,
                TextLine("Name"),
                ConstructorEnd,
                ElementEnd,
                ComplexEnd,
            ]);
    }

    /// <summary>An extension that WPF writes at once keeps its place among the properties of the element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OptimizedExtensionKeepsItsPlaceAmongTheProperties()
    {
        var bytes = ButtonWithName();

        var shape = Describe(Update(bytes, Extract(bytes, false, "{StaticResource Key}")));

        await Assert.That(shape).IsEquivalentTo(
            [
                $"{ContentExtension}.StaticResourceExtension string Key",
                PropertyLine("System.Windows.FrameworkElement", "Name", OtherName),
            ]);
    }

    /// <summary>A value that starts with the escape of a brace is a literal.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="expected">The string of the record.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{}{Binding Path=Name}", "{Binding Path=Name}")]
    [Arguments("{}{0} items", "{0} items")]
    [Arguments("{}", "")]
    public async Task EscapedBraceStaysALiteral(string text, string expected)
    {
        var bytes = Single(BamlRecordType.Property, [Content()], OriginalContent);

        var record = FindProperty(Update(bytes, Extract(bytes, false, text)));

        await Assert.That(record.Type).IsEqualTo(BamlRecordType.PropertyWithConverter);
        await Assert.That(record.Value).IsEqualTo(expected);
    }

    /// <summary>A value that is not valid markup extension syntax, or names something that is not found, is refused with the message of WPF.</summary>
    /// <param name="text">The changed value.</param>
    /// <param name="message">The message of the exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{Binding Path=Name", NotClosed)]
    [Arguments("{Binding Path=Name} trailing", Trailing)]
    [Arguments("{Binding Path=A, Path=B}", Duplicate)]
    [Arguments("{Binding Path=Name, Mode}", NoValue)]
    [Arguments("{Binding Foo=1}", UnknownProperty)]
    [Arguments("{Binding ,Path=Name}", FirstDelimiter)]
    [Arguments("{Binding Path=A,, Mode=TwoWay}", DoubleDelimiter)]
    [Arguments("{Binding Path=x'y'}", QuoteInName)]
    [Arguments("{Button}", ButtonNotExtension)]
    [Arguments("{t:BamlTestPlainType}", PlainNotExtension)]
    [Arguments("{x:Type NoSuchType}", $"Type reference cannot find public type named 'NoSuchType'.{MapperSuffix}")]
    [Arguments("{x:Type q:Button}", $"'q' is an undeclared namespace.{MapperSuffix}")]
    [Arguments("{x:Static Brushes.NoSuchBrush}", $"Cannot find the static member 'NoSuchBrush' on the type 'Brushes'.{MapperSuffix}")]
    [Arguments("{x:Static NoSuchType.Red}", $"Cannot find type 'NoSuchType'. Type names are case sensitive.{MapperSuffix}")]
    [Arguments("{x:Static Red}", $"'Red' member is not valid because it does not have a qualifying type name.{MapperSuffix}")]
    [Arguments("{TemplateBinding Background}", $"'Background' member is not valid because it does not have a qualifying type name.{MapperSuffix}")]
    [Arguments("{TemplateBinding Control.NoSuchProperty}", $"Cannot find the static member 'NoSuchPropertyProperty' on the type 'Control'.{MapperSuffix}")]
    [Arguments("{Binding Source={x:Type NoSuchType}}", $"Type reference cannot find public type named 'NoSuchType'.{MapperSuffix}")]
    public async Task InvalidExtensionIsRefusedLikeWpf(string text, string message)
    {
        var bytes = ExtensionDocument();
        var resources = Extract(bytes, false, text);

        var exception = await Assert.That(() => Update(bytes, resources)).Throws<XamlParseException>();

        await Assert.That(exception!.Message).IsEqualTo(message);
    }

    /// <summary>An extension whose type cannot be resolved is refused, as WPF's writer refuses the unknown element at the next element.</summary>
    /// <param name="text">The changed value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{Missing}")]
    [Arguments("{Missing Path=Name}")]
    [Arguments("{q:Binding}")]
    [Arguments("{0} items")]
    public async Task UnresolvedExtensionIsRefused(string text)
    {
        var bytes = ExtensionDocument();
        var resources = Extract(bytes, false, text);

        var exception = await Assert.That(() => Update(bytes, resources)).Throws<InvalidOperationException>();

        await Assert.That(exception!.Message).IsEqualTo("Unrecognized section in markup extension.");
    }

    /// <summary>
    /// An extension is only compiled for a property that holds one element. WPF's writer handles the start of a list, array or dictionary
    /// property in no other way than refusing it, so a property of a list type is refused as an unrecognized section.
    /// </summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExtensionForAPropertyThatHoldsAListIsRefused()
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        _ = document.Add(BamlRecordType.Property, [BamlTestDocument.KnownProperty("DockPanel_Children")], OriginalContent);
        var bytes = document.EndElement().End().ToBytes();
        var resources = Extract(bytes, false);
        resources[new(ButtonUid, "System.Windows.Controls.DockPanel", "Children")].Content = "{Binding}";

        var exception = await Assert.That(() => Update(bytes, resources)).Throws<InvalidOperationException>();

        await Assert.That(exception!.Message).IsEqualTo("Unrecognized section in markup extension.");
    }

    /// <summary>The records that the compiler writes are read by the BAML reader of the localizer, and written again unchanged.</summary>
    /// <param name="text">The changed value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{Binding Path=Name, Mode=TwoWay}")]
    [Arguments("{Binding Name, Mode=TwoWay}")]
    [Arguments("{t:BamlTestPair {x:Null}, b}")]
    [Arguments("{Binding RelativeSource={RelativeSource Mode=FindAncestor, AncestorType={x:Type Grid}}}")]
    [Arguments("{Binding Source={StaticResource {x:Type Button}}}")]
    [Arguments("{x:Array Type={x:Type Button}}")]
    public async Task CompiledExtensionIsReadAndWrittenAgainByTheLocalizer(string text)
    {
        var bytes = ExtensionDocument();
        var updated = Update(bytes, Extract(bytes, false, text));

        var again = Update(updated, Extract(updated, false));

        await Assert.That(again).IsEquivalentTo(updated);
    }

    /// <summary>Describes the line of an element start.</summary>
    /// <param name="typeName">The full name of the type.</param>
    /// <returns>The line.</returns>
    private static string ElementLine(string typeName) => $"ElementStart {typeName}";

    /// <summary>Describes the line of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The line.</returns>
    private static string TextLine(string text) => $"Text {text}";

    /// <summary>Describes the line of a property with a string value.</summary>
    /// <param name="owner">The full name of the owner type.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The line.</returns>
    private static string PropertyLine(string owner, string name, string value) => $"Property {owner}.{name} = {value}";

    /// <summary>Creates a document of a button that has a content and a name.</summary>
    /// <returns>The bytes of the document.</returns>
    private static byte[] ButtonWithName()
    {
        var document = Header().Element(ButtonClass, ButtonUid);
        _ = document.Add(BamlRecordType.Property, [Content()], OriginalContent);
        _ = document.Add(BamlRecordType.Property, [BamlTestDocument.KnownProperty("FrameworkElement_Name")], OtherName);
        return document.EndElement().End().ToBytes();
    }

    /// <summary>Compiles a value as the content of a button and describes the records that result.</summary>
    /// <param name="text">The changed value.</param>
    /// <returns>The description of every record that the button holds after its Uid.</returns>
    private static string[] Compile(string text)
    {
        var bytes = ExtensionDocument();
        return Describe(Update(bytes, Extract(bytes, false, text)));
    }

    /// <summary>Creates a document that has one button with a string content, and that declares the namespace of the test extensions.</summary>
    /// <returns>The bytes of the document.</returns>
    private static byte[] ExtensionDocument()
    {
        var document = Header();
        _ = document.Add(BamlRecordType.AssemblyInfo, [TestAssembly], typeof(BamlTestPairExtension).Assembly.FullName!);
        _ = document.Add(BamlRecordType.PIMapping, [TestAssembly], TestNamespace, "RPF.Baml.Tests");
        document.Add(BamlRecordType.XmlnsProperty, [], "t", TestNamespace).SetIds([(short)TestAssembly]);
        _ = document.Element(ButtonClass, ButtonUid);
        _ = document.Add(BamlRecordType.Property, [Content()], OriginalContent);
        return document.EndElement().End().ToBytes();
    }

    /// <summary>Describes the records of the button of a document, without the map table records.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>A line for every record between the Uid of the button and its end.</returns>
    private static string[] Describe(byte[] bytes)
    {
        var records = BamlRecordParser.Parse(bytes).Records;
        var map = Map(bytes);
        List<string> shape = [];
        var inside = false;
        foreach (var record in records)
        {
            if (record.Type is BamlRecordType.AssemblyInfo or BamlRecordType.TypeInfo or BamlRecordType.AttributeInfo or BamlRecordType.StringInfo
                or BamlRecordType.TypeSerializerInfo)
            {
                continue;
            }

            if (!inside)
            {
                inside = record.Type == BamlRecordType.DefAttribute;
                continue;
            }

            shape.Add(Describe(record, map));
        }

        // The last records end the button and the document.
        shape.RemoveRange(shape.Count - EndingRecordCount, EndingRecordCount);
        return [.. shape];
    }

    /// <summary>Describes a record by the names that its identifiers stand for.</summary>
    /// <param name="record">The record.</param>
    /// <param name="map">The map table of the document.</param>
    /// <returns>The description.</returns>
    private static string Describe(BamlRecord record, BamlMapTable map) => record.Type switch
    {
        BamlRecordType.ElementStart => ElementLine(map.GetTypeName((short)record.Numbers[0])),
        BamlRecordType.Text => TextLine(record.Value),
        BamlRecordType.Property => $"Property {Attribute(map, record)} = {record.Value}",
        BamlRecordType.PropertyComplexStart => $"PropertyComplexStart {Attribute(map, record)}",
        BamlRecordType.PropertyTypeReference => $"PropertyTypeReference {Attribute(map, record)} = {map.GetTypeName((short)record.Numbers[1])}",
        BamlRecordType.PropertyWithExtension => DescribeExtension(record, map),
        BamlRecordType.PropertyCustom => $"PropertyCustom {Attribute(map, record)} [{DescribeBytes(record.Data)}]",
        BamlRecordType.PropertyWithConverter => DescribeConverter(map, record),
        _ => record.Type.ToString(),
    };

    /// <summary>Describes a record of a property with a converter.</summary>
    /// <param name="map">The map table of the document.</param>
    /// <param name="record">The record.</param>
    /// <returns>The description: the attribute, the text and the name of the converter type.</returns>
    private static string DescribeConverter(BamlMapTable map, BamlRecord record) =>
        $"PropertyWithConverter {Attribute(map, record)} = {record.Value} [{map.GetTypeName((short)record.Numbers[1])}]";

    /// <summary>Describes bytes as decimal numbers separated by spaces.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The description.</returns>
    private static string DescribeBytes(byte[] data)
    {
        StringBuilder builder = new();
        for (var i = 0; i < data.Length; i++)
        {
            _ = builder.Append(i == 0 ? string.Empty : " ").Append(data[i].ToString(CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    /// <summary>Describes a record of a property with an extension.</summary>
    /// <param name="record">The record.</param>
    /// <param name="map">The map table of the document.</param>
    /// <returns>The description: the extension, what the value is, and the value.</returns>
    private static string DescribeExtension(BamlRecord record, BamlMapTable map)
    {
        var field = record.Numbers[1];
        var extension = BamlKnownTypes.GetName((int)(field & ExtensionMask));
        var valueId = (short)record.Numbers[2];
        return $"PropertyWithExtension {Attribute(map, record)} = {extension} {DescribeValue(map, field, extension, valueId)}";
    }

    /// <summary>Describes the value of an extension record.</summary>
    /// <param name="map">The map table of the document.</param>
    /// <param name="field">The extension field of the record.</param>
    /// <param name="extension">The full name of the extension.</param>
    /// <param name="valueId">The identifier of the value.</param>
    /// <returns>What the value is, and the value.</returns>
    private static string DescribeValue(BamlMapTable map, long field, string extension, short valueId)
    {
        if ((field & TypeValueFlag) != 0)
        {
            return $"type {map.GetTypeName(valueId)}";
        }

        var isMember = (field & StaticValueFlag) != 0 || extension is "System.Windows.Markup.StaticExtension" or "System.Windows.TemplateBindingExtension";
        return isMember
            ? $"member {map.GetTypeName(map.GetAttributeOwner(valueId))}.{map.GetAttributeName(valueId)}"
            : $"string {map.GetString(valueId)}";
    }

    /// <summary>Gets the owner and the name of the attribute of a property record.</summary>
    /// <param name="map">The map table of the document.</param>
    /// <param name="record">The record.</param>
    /// <returns>The owner type, a dot, and the name.</returns>
    private static string Attribute(BamlMapTable map, BamlRecord record)
    {
        var id = record.FirstId;
        return $"{map.GetTypeName(map.GetAttributeOwner(id))}.{map.GetAttributeName(id)}";
    }
}
