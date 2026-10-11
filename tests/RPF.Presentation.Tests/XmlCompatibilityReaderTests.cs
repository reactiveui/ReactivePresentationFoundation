// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks markup-compatibility filtering against WPF's streaming reader.</summary>
public sealed class XmlCompatibilityReaderTests
{
    /// <summary>The markup-compatibility namespace declaration shared by the fixtures.</summary>
    private const string Declarations = "xmlns:mc='http://schemas.openxmlformats.org/markup-compatibility/2006' xmlns:u='urn:unknown' xmlns:k='urn:known'";

    /// <summary>A supported namespace used by the fixtures.</summary>
    private const string KnownNamespace = "urn:known";

    /// <summary>An unsupported namespace used by the fixtures.</summary>
    private const string UnknownNamespace = "urn:unknown";

    /// <summary>A legacy namespace used by the fixtures.</summary>
    private const string OldNamespace = "urn:old";

    /// <summary>The first fixture attribute name.</summary>
    private const string FirstAttribute = "first";

    /// <summary>The second fixture attribute name.</summary>
    private const string SecondAttribute = "second";

    /// <summary>Maps two fixture namespaces to each other for the cycle test.</summary>
    /// <param name="original">The input namespace.</param>
    /// <param name="replacement">The mapped namespace, when supported.</param>
    /// <returns>Whether the input is one of the two mapped namespaces.</returns>
    public static bool CycleNamespace(string original, out string replacement)
    {
        replacement = original switch
        {
            OldNamespace => KnownNamespace,
            KnownNamespace => OldNamespace,
            _ => string.Empty,
        };
        return original is OldNamespace or KnownNamespace;
    }

    /// <summary>Unrecognized ignorable elements and their contents are skipped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IgnorableElementsAndAttributesAreFiltered()
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' u:extra='hidden' visible='yes'><u:skip><child/></u:skip><kept/></root>");
        Advance(reader);
        await Assert.That(reader.GetAttribute("extra", UnknownNamespace)).IsNull();
        await Assert.That(reader.GetAttribute("visible")).IsEqualTo("yes");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,kept,/root");
    }

    /// <summary>ProcessContent exposes children while removing the unknown wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProcessContentRemovesWrapperButKeepsChildren()
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' mc:ProcessContent='u:wrapper'><u:wrapper><child/></u:wrapper><tail/></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,child,tail,/root");
    }

    /// <summary>A required unknown namespace is rejected while a supported namespace is accepted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MustUnderstandEnforcesNamespaceSupport()
    {
        using var supported = CreateReader($"<root {Declarations} mc:MustUnderstand='k'/>");
        await Assert.That(ReadElements(supported)).IsEqualTo("root");
        using var unsupported = CreateReader($"<root {Declarations} mc:MustUnderstand='u'/>");
        await Assert.That(() => ReadElements(unsupported)).Throws<XmlException>();
    }

    /// <summary>AlternateContent selects the first choice whose required namespaces are supported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlternateContentSelectsSupportedChoice()
    {
        using var reader = CreateReader($"<root {Declarations}><mc:AlternateContent>" +
            "<mc:Choice Requires='u'><bad/></mc:Choice><mc:Choice Requires='k'><chosen/></mc:Choice>" +
            "<mc:Fallback><fallback/></mc:Fallback></mc:AlternateContent></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,chosen,/root");
    }

    /// <summary>AlternateContent selects fallback when no choice is understood.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlternateContentFallsBack()
    {
        using var reader = CreateReader($"<root {Declarations}><mc:AlternateContent><mc:Choice Requires='u'><bad/></mc:Choice><mc:Fallback><fallback/></mc:Fallback></mc:AlternateContent></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,fallback,/root");
    }

    /// <summary>AlternateContent enforces the required choice grammar.</summary>
    /// <param name="body">The malformed content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<mc:Choice><selected/></mc:Choice>")]
    [Arguments("<mc:Fallback/><mc:Choice Requires='k'/>")]
    [Arguments("<mc:Choice Requires='k'/><mc:Fallback/><mc:Fallback/>")]
    public async Task AlternateContentRejectsMalformedGrammar(string body)
    {
        using var reader = CreateReader($"<root {Declarations}><mc:AlternateContent>{body}</mc:AlternateContent></root>");
        await Assert.That(() => ReadElements(reader)).Throws<XmlException>();
    }

    /// <summary>Checks how preservation directives affect ignorable elements and attributes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreserveDirectivesDoNotExposeUnknownMarkup()
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' mc:PreserveElements='u:keep' mc:PreserveAttributes='u:keep' u:keep='value' u:drop='hidden'><u:keep/><u:drop/></root>");
        Advance(reader);
        await Assert.That(reader.GetAttribute("keep", UnknownNamespace)).IsNull();
        await Assert.That(reader.GetAttribute("drop", UnknownNamespace)).IsNull();
        await Assert.That(ReadElements(reader)).IsEqualTo("root,/root");
    }

    /// <summary>Checks namespace scope in processed content after a prefix is rebound.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProcessContentUsesScopedPrefixBindings()
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' mc:ProcessContent='u:wrapper'><u:wrapper><child xmlns:u='urn:other'><u:leaf/></child></u:wrapper></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,child,u:leaf,/child,/root");
    }

    /// <summary>Checks filtered attribute navigation and underlying line information.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttributeNavigationAndLineInfoRemainConsistent()
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u'\n visible='yes' u:hidden='no' other='two'/>");
        Advance(reader);
        var result = InspectAttributes(reader);
        await Assert.That(result).IsEqualTo("5:True:1|xmlns:mc:1,xmlns:u:1,xmlns:k:1,visible:2,other:2|root");
    }

    /// <summary>Indexed attribute access skips filtered attributes and preserves the cursor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexedAttributesUseVisibleOrderAndKeepCurrentPosition()
    {
        const int firstVisibleIndex = 3;
        const int secondVisibleIndex = 4;
        const int visibleCount = 5;
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' first='one' u:hidden='x' second='two'/>");
        Advance(reader);
        await Assert.That(reader.AttributeCount).IsEqualTo(visibleCount);
        await Assert.That(reader.GetAttribute(firstVisibleIndex)).IsEqualTo("one");
        await Assert.That(reader.GetAttribute(secondVisibleIndex)).IsEqualTo("two");
        await Assert.That(reader.NodeType).IsEqualTo(XmlNodeType.Element);
        reader.MoveToAttribute(secondVisibleIndex);
        await Assert.That(reader.Name).IsEqualTo(SecondAttribute);
        await Assert.That(reader.GetAttribute(firstVisibleIndex)).IsEqualTo("one");
        await Assert.That(reader.Name).IsEqualTo(SecondAttribute);
        await Assert.That(() => reader.MoveToAttribute(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => reader.MoveToAttribute(visibleCount)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(reader.MoveToNextAttribute()).IsFalse();
        await Assert.That(reader.Name).IsEqualTo(SecondAttribute);
    }

    /// <summary>Named navigation cannot expose ignored attributes and restores the current position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedNavigationRejectsHiddenAttributesWithoutMoving()
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' first='one' u:hidden='x' k:visible='two'/>");
        Advance(reader);
        await Assert.That(reader.MoveToAttribute(FirstAttribute)).IsTrue();
        await Assert.That(reader.MoveToAttribute("u:hidden")).IsFalse();
        await Assert.That(reader.Name).IsEqualTo(FirstAttribute);
        await Assert.That(reader.MoveToAttribute("hidden", UnknownNamespace)).IsFalse();
        await Assert.That(reader.Name).IsEqualTo(FirstAttribute);
        await Assert.That(reader.GetAttribute("u:hidden")).IsNull();
        await Assert.That(reader.Name).IsEqualTo(FirstAttribute);
        await Assert.That(reader.MoveToAttribute("visible", KnownNamespace)).IsTrue();
        await Assert.That(reader.Value).IsEqualTo("two");
        await Assert.That(reader.MoveToElement()).IsTrue();
        await Assert.That(reader.Name).IsEqualTo("root");
    }

    /// <summary>Ordinary XML attributes remain accessible when no compatibility filtering applies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrdinaryAttributesSupportAllNavigationForms()
    {
        using var reader = CreateReader("<root xmlns:k='urn:known' first='one' k:second='two'/>");
        Advance(reader);
        await Assert.That(reader.GetAttribute(1)).IsEqualTo("one");
        await Assert.That(reader.GetAttribute(FirstAttribute)).IsEqualTo("one");
        await Assert.That(reader.GetAttribute(SecondAttribute, KnownNamespace)).IsEqualTo("two");
        await Assert.That(reader.MoveToAttribute(FirstAttribute)).IsTrue();
        await Assert.That(reader.MoveToNextAttribute()).IsTrue();
        await Assert.That(reader.Name).IsEqualTo("k:second");
        await Assert.That(reader.MoveToAttribute(SecondAttribute, KnownNamespace)).IsTrue();
        await Assert.That(reader.ReadAttributeValue()).IsTrue();
        await Assert.That(reader.Value).IsEqualTo("two");
        await Assert.That(reader.MoveToElement()).IsTrue();
    }

    /// <summary>Maps a legacy namespace to a supported replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaredNamespaceMappingChangesExposedNames()
    {
        using var reader = CreateReader("<root xmlns:o='urn:old'><o:item o:attribute='value'/></root>");
        DeclareCompatibility(reader, KnownNamespace, OldNamespace);
        Advance(reader);
        Advance(reader);
        await Assert.That(reader.NamespaceURI).IsEqualTo(KnownNamespace);
        await Assert.That(reader.GetAttribute("attribute", KnownNamespace)).IsNull();
        await Assert.That(reader.GetAttribute("attribute", OldNamespace)).IsEqualTo("value");
        await Assert.That(reader.LookupNamespace("o")).IsEqualTo(KnownNamespace);
    }

    /// <summary>Records that registering reverse namespace mappings does not immediately fail.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamespaceMappingAcceptsReverseDeclaration()
    {
        using var reader = CreateReader("<root xmlns:o='urn:old'><o:item/></root>");
        DeclareCompatibility(reader, KnownNamespace, OldNamespace);
        DeclareCompatibility(reader, OldNamespace, KnownNamespace);
        await Assert.That(reader.ReadState).IsEqualTo(ReadState.Initial);
    }

    /// <summary>A callback mapping cycle is detected when the affected namespace is read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CyclicCallbackMappingFailsDuringRead()
    {
        using var reader = CreateCycleReader("<root xmlns:o='urn:old'><o:item/></root>");
        await Assert.That(() => ReadElements(reader)).Throws<XmlException>();
    }

    /// <summary>Captures the visible attribute names and line information.</summary>
    /// <param name="reader">The current element reader.</param>
    /// <returns>The navigation result.</returns>
    private static string InspectAttributes(XmlReader reader)
    {
        var names = new List<string>();
        var line = (IXmlLineInfo)reader;
        var start = $"{reader.AttributeCount}:{line.HasLineInfo()}:{line.LineNumber}";
        if (reader.MoveToFirstAttribute())
        {
            do
            {
                names.Add($"{reader.Name}:{line.LineNumber}");
            }
            while (reader.MoveToNextAttribute());
        }

        _ = reader.MoveToElement();
        return $"{start}|{string.Join(',', names)}|{reader.Name}";
    }

    /// <summary>Adds a namespace compatibility mapping.</summary>
    /// <param name="reader">The compatibility reader.</param>
    /// <param name="replacement">The replacement namespace.</param>
    /// <param name="original">The original namespace.</param>
    private static void DeclareCompatibility(XmlReader reader, string replacement, string original) =>
        _ = reader.GetType().GetMethod("DeclareNamespaceCompatibility", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .Invoke(reader, [replacement, original]);

    /// <summary>Creates a reader whose namespace callback has a cycle.</summary>
    /// <param name="markup">The XML fixture.</param>
    /// <returns>The reader under test.</returns>
    private static XmlReader CreateCycleReader(string markup)
    {
        var type = GetReaderType();
        var callbackType = type.Assembly.GetType("System.Windows.Markup.IsXmlNamespaceSupportedCallback", true)!;
        var callback = Delegate.CreateDelegate(callbackType, typeof(XmlCompatibilityReaderTests).GetMethod(nameof(CycleNamespace))!);
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(XmlReader), callbackType], null)!;
        return (XmlReader)constructor.Invoke([XmlReader.Create(new StringReader(markup)), callback]);
    }

    /// <summary>Advances the synchronous reader once.</summary>
    /// <param name="reader">The reader.</param>
    private static void Advance(XmlReader reader) => _ = reader.Read();

    /// <summary>Reads the element names exposed by the compatibility layer, including the current node.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>A comma-separated sequence of names.</returns>
    private static string ReadElements(XmlReader reader)
    {
        var names = new List<string>();
        do
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                names.Add(reader.Name);
            }
            else if (reader.NodeType == XmlNodeType.EndElement)
            {
                names.Add($"/{reader.Name}");
            }
        }
        while (reader.Read());

        return string.Join(',', names);
    }

    /// <summary>Creates the internal compatibility reader with one known extension namespace.</summary>
    /// <param name="markup">The XML fixture.</param>
    /// <returns>The reader under test.</returns>
    private static XmlReader CreateReader(string markup)
    {
        var type = GetReaderType();
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(XmlReader), typeof(IEnumerable<string>)], null)!;
        return (XmlReader)constructor.Invoke([XmlReader.Create(new StringReader(markup)), new[] { KnownNamespace }]);
    }

    /// <summary>Finds the compatibility reader in its implementation assembly.</summary>
    /// <returns>The internal reader type.</returns>
    private static Type GetReaderType()
    {
        const string typeName = "System.Windows.Markup.XmlCompatibilityReader";
        return typeof(DependencyObject).Assembly.GetType(typeName) ?? typeof(XamlReader).Assembly.GetType(typeName, true)!;
    }
}
