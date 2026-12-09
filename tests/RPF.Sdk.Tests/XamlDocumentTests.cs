// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Xml;

namespace RPF.Sdk.Tests;

/// <summary>Checks that the XmlReader-based XAML reader reproduces what the compiler needs from the XML.</summary>
public sealed class XamlDocumentTests
{
    /// <summary>The presentation namespace used by the sample documents.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XAML language namespace used by the sample documents.</summary>
    private const string Language = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The dictionary reference attribute rewritten by the rebaser.</summary>
    private const string SourceAttribute = "Source";

    /// <summary>The application startup attribute rewritten by the rebaser.</summary>
    private const string StartupAttribute = "StartupUri";

    /// <summary>The linked startup page used by the rebaser tests.</summary>
    private const string MainPage = "Main.xaml";

    /// <summary>The CLR namespace declared for the local prefix in the sample documents.</summary>
    private const string LocalNamespace = "clr-namespace:Demo";

    /// <summary>The prefix bound to <see cref="LocalNamespace"/>.</summary>
    private const string LocalPrefix = "local";

    /// <summary>The line of the second row in the sample documents.</summary>
    private const int SecondLine = 2;

    /// <summary>The column where the indented child tag name starts.</summary>
    private const int ChildTagColumn = 4;

    /// <summary>The column where the first attribute of the indented child starts.</summary>
    private const int ChildAttributeColumn = 11;

    /// <summary>The line where the malformed sample document fails.</summary>
    private const int FailureLine = 3;

    /// <summary>The number of child items in the mixed-content sample.</summary>
    private const int MixedChildCount = 3;

    /// <summary>The number of mismatches shown when the repository comparison fails.</summary>
    private const int ReportedMismatches = 10;

    /// <summary>The index of the fourth reference in the rebaser sample.</summary>
    private const int FourthReference = 3;

    /// <summary>Reads names, attributes and source positions without exposing namespace declarations as attributes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseReadsNamesAttributesAndPositions()
    {
        var root = XamlDocument.Parse(
            $"<Window xmlns=\"{Presentation}\" xmlns:x=\"{Language}\" x:Class=\"App.Main\">\n  <Button Content=\"OK\" />\n</Window>");
        XamlName expected = new(Presentation, "Window");
        var button = root.Elements()[0];

        await Assert.That(root.Name).IsEqualTo(expected);
        await Assert.That(root.Attributes().Length).IsEqualTo(1);
        await Assert.That(root.Attribute(XamlSyntax.Language + "Class")?.Value).IsEqualTo("App.Main");
        await Assert.That(button.Parent).IsEqualTo(root);
        await Assert.That(button.LineNumber).IsEqualTo(SecondLine);
        await Assert.That(button.LinePosition).IsEqualTo(ChildTagColumn);
        await Assert.That(button.Attribute("Content")?.LinePosition).IsEqualTo(ChildAttributeColumn);
    }

    /// <summary>Drops whitespace between elements but keeps meaningful text and CDATA in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseKeepsSignificantTextAndMarksCData()
    {
        var root = XamlDocument.Parse("<Paragraph>\n  Hello <Bold>there</Bold>\n  <![CDATA[ raw ]]>\n</Paragraph>");
        var count = root.Nodes().Length;
        var firstIsPlainHello = root.Nodes()[0] is XamlText { IsCData: false } first && first.Value.Contains("Hello", StringComparison.Ordinal);
        var secondIsBold = root.Nodes()[1] is XamlElement { Name.LocalName: "Bold" };
        var thirdIsCData = root.Nodes()[2] is XamlText { IsCData: true, Value: " raw " };

        await Assert.That(count).IsEqualTo(MixedChildCount);
        await Assert.That(firstIsPlainHello).IsTrue();
        await Assert.That(secondIsBold).IsTrue();
        await Assert.That(thirdIsCData).IsTrue();
        await Assert.That(root.HasElements).IsTrue();
        await Assert.That(root.Value).Contains("there");
    }

    /// <summary>Preserves whitespace only where xml:space asks for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseHonorsXmlSpacePreserve()
    {
        var root = XamlDocument.Parse("<Run xml:space=\"preserve\">  </Run>");

        await Assert.That(root.Value).IsEqualTo("  ");
    }

    /// <summary>Resolves prefixes and the default namespace through enclosing elements.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NamespaceLookupWalksEnclosingElements()
    {
        var root = XamlDocument.Parse(
            $"<A xmlns=\"{Presentation}\" xmlns:x=\"{Language}\"><B xmlns:{LocalPrefix}=\"{LocalNamespace}\"><C /></B></A>");
        var inner = root.Elements()[0].Elements()[0];

        await Assert.That(inner.GetDefaultNamespace().NamespaceName).IsEqualTo(Presentation);
        await Assert.That(inner.GetNamespaceOfPrefix("x")?.NamespaceName).IsEqualTo(Language);
        await Assert.That(inner.GetNamespaceOfPrefix(LocalPrefix)?.NamespaceName).IsEqualTo(LocalNamespace);
        await Assert.That(root.GetNamespaceOfPrefix(LocalPrefix)).IsNull();
        await Assert.That(root.GetNamespaceOfPrefix("xml")?.NamespaceName).IsEqualTo("http://www.w3.org/XML/1998/namespace");
    }

    /// <summary>Concatenates text from nested elements the way an element value is defined.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueConcatenatesDescendantText()
    {
        var root = XamlDocument.Parse("<A>one<B>two<C>three</C></B>four</A>");

        await Assert.That(root.Value).IsEqualTo("onetwothreefour");
    }

    /// <summary>Lists elements in document order, starting with the element itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DescendantsAndSelfUsesDocumentOrder()
    {
        var root = XamlDocument.Parse("<A><B><C /></B><D /></A>");
        var names = new StringBuilder();
        foreach (var element in root.DescendantsAndSelf())
        {
            _ = names.Append(element.Name.LocalName);
        }

        await Assert.That(names.ToString()).IsEqualTo("ABCD");
    }

    /// <summary>Lets a caller replace attribute values while the element and its parent are known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RewriterReplacesAttributeValuesWithElementContext()
    {
        var recorder = new UpperCasingRewriter();
        var root = XamlDocument.Parse($"<A {SourceAttribute}=\"one\"><B {SourceAttribute}=\"two\" /></A>", recorder.Rewrite);

        await Assert.That(root.Attribute(SourceAttribute)?.Value).IsEqualTo("ONE");
        await Assert.That(root.Elements()[0].Attribute(SourceAttribute)?.Value).IsEqualTo("TWO");
        await Assert.That(recorder.Seen).IsEqualTo("A:root:Source,B:child:Source");
    }

    /// <summary>Copies a subtree without a parent, without the skipped attribute and without inherited prefixes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloneIsDetachedAndOmitsSkippedAttribute()
    {
        var root = XamlDocument.Parse(
            $"<A xmlns:x=\"{Language}\" xmlns:{LocalPrefix}=\"{LocalNamespace}\"><B x:Key=\"k\" Name=\"n\" xmlns:own=\"clr-namespace:Own\"><C>text</C></B></A>");
        var original = root.Elements()[0];

        var copy = original.Clone(XamlSyntax.Language + "Key");

        await Assert.That(copy.Parent).IsNull();
        await Assert.That(copy.Attribute(XamlSyntax.Language + "Key")).IsNull();
        await Assert.That(copy.Attribute("Name")?.Value).IsEqualTo("n");
        await Assert.That(copy.Elements()[0].Parent).IsEqualTo(copy);
        await Assert.That(copy.Value).IsEqualTo("text");
        await Assert.That(copy.GetNamespaceOfPrefix("own")?.NamespaceName).IsEqualTo("clr-namespace:Own");
        await Assert.That(copy.GetNamespaceOfPrefix(LocalPrefix)).IsNull();
        await Assert.That(original.Attribute(XamlSyntax.Language + "Key")).IsNotNull();
    }

    /// <summary>Reports malformed XML through the reader's own exception with a source position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MalformedXmlThrowsXmlExceptionWithPosition()
    {
        var failure = await Assert.That(static () => XamlDocument.Parse("<A>\n  <B>\n</A>")).Throws<XmlException>();

        await Assert.That(failure?.LineNumber).IsEqualTo(FailureLine);
    }

    /// <summary>Rejects internal entity declarations before expansion, matching the WPF markup compiler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseRejectsInternalDtd()
    {
        const string xml = "<!DOCTYPE Page [<!ENTITY value \"expanded\">]><Page Text=\"&value;\" />";

        _ = await Assert.That(static () => XamlDocument.Parse(xml)).ThrowsExactly<XmlException>();
    }

    /// <summary>Rejects an external subset before attempting to resolve its URI.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseRejectsExternalDtd()
    {
        const string xml = "<!DOCTYPE Page SYSTEM \"file:///nonexistent/rpf.dtd\"><Page />";

        _ = await Assert.That(static () => XamlDocument.Parse(xml)).ThrowsExactly<XmlException>();
    }

    /// <summary>Applies the same DTD policy when a source file is loaded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadRejectsInternalDtd()
    {
        var file = Path.Combine(Path.GetTempPath(), $"RpfXamlDtd-{Guid.NewGuid():N}.xaml");
        try
        {
            await File.WriteAllTextAsync(file, "<!DOCTYPE Page [<!ENTITY value \"expanded\">]><Page Text=\"&value;\" />");

            _ = await Assert.That(() => XamlDocument.Load(file)).ThrowsExactly<XmlException>();
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>Matches the line, column, name, attribute and text results of the LINQ to XML loader on every repository XAML file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RepositoryXamlMatchesLinqToXmlLoader()
    {
        var root = FindRepositoryRoot();
        var mismatches = new List<string>();
        var count = 0;
        foreach (var file in Directory.EnumerateFiles(root, "*.xaml", SearchOption.AllDirectories))
        {
            if (IsGeneratedOrDocumentation(file, root) || !TryLoadWithLinq(file, out var expected))
            {
                continue;
            }

            count++;
            Compare(expected, XamlDocument.Load(file), Path.GetRelativePath(root, file), mismatches);
        }

        var report = new StringBuilder();
        for (var index = 0; index < mismatches.Count && index < ReportedMismatches; index++)
        {
            _ = report.AppendLine(mismatches[index]);
        }

        await Assert.That(count).IsGreaterThan(0);
        await Assert.That(report.ToString()).IsEqualTo(string.Empty);
    }

    /// <summary>Rewrites dictionary Source values to component paths using the selected pages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceRebaserMapsDictionaryAndStartupReferences()
    {
        var project = Path.Combine(Path.GetTempPath(), "RPF", "Rebaser");
        var sources = new Dictionary<string, string>(CompilerInputs.PathComparer)
        {
            [Path.Combine(project, "Themes", "Light.xaml")] = "Linked/Light.xaml",
            [Path.Combine(project, MainPage)] = MainPage,
        };
        var rebaser = new SourceRebaser(Path.Combine(project, "App.xaml"), project, "Demo", sources);

        var app = XamlDocument.Parse(
            $"<Application xmlns=\"{Presentation}\" {StartupAttribute}=\"{MainPage}\">" +
            $"<ResourceDictionary {SourceAttribute}=\"Themes/Light.xaml\" />" +
            $"<ResourceDictionary {SourceAttribute}=\"pack://application:,,,/Demo;component/Other.xaml\" />" +
            $"<ResourceDictionary {SourceAttribute}=\"/Absolute.xaml\" />" +
            $"<ResourceDictionary {SourceAttribute}=\"Themes/Missing.xaml\" />" +
            "</Application>",
            rebaser.Rewrite);

        await Assert.That(app.Attribute(StartupAttribute)?.Value).IsEqualTo(MainPage);
        await Assert.That(app.Elements()[0].Attribute(SourceAttribute)?.Value).IsEqualTo("/Demo;component/Linked/Light.xaml");
        await Assert.That(app.Elements()[1].Attribute(SourceAttribute)?.Value).IsEqualTo("/Demo;component/Other.xaml");
        await Assert.That(app.Elements()[2].Attribute(SourceAttribute)?.Value).IsEqualTo("/Absolute.xaml");
        await Assert.That(app.Elements()[FourthReference].Attribute(SourceAttribute)?.Value).IsEqualTo("/Demo;component/Themes/Missing.xaml");
    }

    /// <summary>Maps a linked application's startup page to its logical path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceRebaserMapsLinkedStartupPage()
    {
        var project = Path.Combine(Path.GetTempPath(), "RPF", "Rebaser");
        var sources = new Dictionary<string, string>(CompilerInputs.PathComparer)
        {
            [Path.Combine(project, "Views", MainPage)] = "Linked/Main.xaml",
        };
        var rebaser = new SourceRebaser(Path.Combine(project, "App.xaml"), project, "Demo", sources);

        var app = XamlDocument.Parse($"<Application xmlns=\"{Presentation}\" {StartupAttribute}=\"Views/Main.xaml\" />", rebaser.Rewrite);
        var other = XamlDocument.Parse($"<Window xmlns=\"{Presentation}\" {StartupAttribute}=\"Views/Main.xaml\" />", rebaser.Rewrite);

        await Assert.That(app.Attribute(StartupAttribute)?.Value).IsEqualTo("Linked/Main.xaml");
        await Assert.That(other.Attribute(StartupAttribute)?.Value).IsEqualTo("Views/Main.xaml");
    }

    /// <summary>Loads a file with LINQ to XML, skipping files that are not well-formed.</summary>
    /// <param name="file">The XAML file.</param>
    /// <param name="root">The loaded root element.</param>
    /// <returns>Whether the file was well-formed.</returns>
    private static bool TryLoadWithLinq(string file, out XElement root)
    {
        try
        {
            root = XDocument.Load(file, LoadOptions.SetLineInfo).Root!;
            return true;
        }
        catch (XmlException)
        {
            root = null!;
            return false;
        }
    }

    /// <summary>Compares one element and its content with the LINQ to XML result.</summary>
    /// <param name="expected">The LINQ to XML element.</param>
    /// <param name="actual">The reader-built element.</param>
    /// <param name="path">The file label for mismatch reports.</param>
    /// <param name="mismatches">The collected differences.</param>
    private static void Compare(XElement expected, XamlElement actual, string path, List<string> mismatches)
    {
        var line = (IXmlLineInfo)expected;
        var location = $"{path}({line.LineNumber},{line.LinePosition})";
        if (expected.Name.NamespaceName != actual.Name.NamespaceName || expected.Name.LocalName != actual.Name.LocalName)
        {
            mismatches.Add($"{location}: name {expected.Name} != {actual.Name}");
            return;
        }

        if (line.LineNumber != actual.LineNumber || line.LinePosition != actual.LinePosition)
        {
            mismatches.Add($"{location}: element position");
        }

        CompareAttributes(expected, actual, location, mismatches);
        CompareContent(expected, actual, path, location, mismatches);
    }

    /// <summary>Compares the attributes of two elements, excluding namespace declarations.</summary>
    /// <param name="expected">The LINQ to XML element.</param>
    /// <param name="actual">The reader-built element.</param>
    /// <param name="location">The element label for mismatch reports.</param>
    /// <param name="mismatches">The collected differences.</param>
    private static void CompareAttributes(XElement expected, XamlElement actual, string location, List<string> mismatches)
    {
        var expectedAttributes = new List<XAttribute>();
        foreach (var attribute in expected.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                expectedAttributes.Add(attribute);
            }
        }

        var actualAttributes = actual.Attributes();
        if (expectedAttributes.Count != actualAttributes.Length)
        {
            mismatches.Add($"{location}: {expectedAttributes.Count} attributes != {actualAttributes.Length}");
            return;
        }

        for (var index = 0; index < expectedAttributes.Count; index++)
        {
            if (!AttributesMatch(expectedAttributes[index], actualAttributes[index], actual))
            {
                mismatches.Add($"{location}: attribute {expectedAttributes[index].Name}");
            }
        }
    }

    /// <summary>Compares the name, value and source position of one attribute and checks its owner link.</summary>
    /// <param name="left">The LINQ to XML attribute.</param>
    /// <param name="right">The reader-built attribute.</param>
    /// <param name="owner">The element that should own the reader-built attribute.</param>
    /// <returns>Whether the attributes agree.</returns>
    private static bool AttributesMatch(XAttribute left, XamlAttribute right, XamlElement owner)
    {
        var line = (IXmlLineInfo)left;
        return left.Name.NamespaceName == right.Name.NamespaceName && left.Name.LocalName == right.Name.LocalName &&
            left.Value == right.Value && line.LineNumber == right.LineNumber && line.LinePosition == right.LinePosition &&
            right.Parent == owner;
    }

    /// <summary>Compares the element and text children of two elements.</summary>
    /// <param name="expected">The LINQ to XML element.</param>
    /// <param name="actual">The reader-built element.</param>
    /// <param name="path">The file label.</param>
    /// <param name="location">The element label for mismatch reports.</param>
    /// <param name="mismatches">The collected differences.</param>
    private static void CompareContent(XElement expected, XamlElement actual, string path, string location, List<string> mismatches)
    {
        var expectedNodes = new List<XNode>();
        foreach (var node in expected.Nodes())
        {
            if (node is XElement or XText)
            {
                expectedNodes.Add(node);
            }
        }

        var actualNodes = actual.Nodes();
        if (expectedNodes.Count != actualNodes.Length)
        {
            mismatches.Add($"{location}: {expectedNodes.Count} nodes != {actualNodes.Length}");
            return;
        }

        for (var index = 0; index < expectedNodes.Count; index++)
        {
            CompareNode(expectedNodes[index], actualNodes[index], path, location, mismatches);
        }
    }

    /// <summary>Compares one child node of two elements.</summary>
    /// <param name="expected">The LINQ to XML node.</param>
    /// <param name="actual">The reader-built node.</param>
    /// <param name="path">The file label.</param>
    /// <param name="location">The parent label for mismatch reports.</param>
    /// <param name="mismatches">The collected differences.</param>
    private static void CompareNode(XNode expected, XamlNode actual, string path, string location, List<string> mismatches)
    {
        if (expected is XElement element && actual is XamlElement child)
        {
            Compare(element, child, path, mismatches);
        }
        else if (expected is XText text && actual is XamlText value)
        {
            var line = (IXmlLineInfo)text;
            var same = text.Value == value.Value && (text is XCData) == value.IsCData &&
                line.LineNumber == value.LineNumber && line.LinePosition == value.LinePosition;
            if (!same)
            {
                mismatches.Add($"{location}: text '{text.Value}'");
            }
        }
        else
        {
            mismatches.Add($"{location}: node kind");
        }
    }

    /// <summary>Excludes build output and archived evidence from the repository scan.</summary>
    /// <param name="file">The candidate file.</param>
    /// <param name="root">The repository root.</param>
    /// <returns>Whether the file is not a maintained source file.</returns>
    private static bool IsGeneratedOrDocumentation(string file, string root)
    {
        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
        return relative.StartsWith("docs/", StringComparison.Ordinal) ||
            relative.Contains("/obj/", StringComparison.Ordinal) ||
            relative.Contains("/bin/", StringComparison.Ordinal) ||
            relative.StartsWith("artifacts/", StringComparison.Ordinal);
    }

    /// <summary>Finds the repository root from the test output directory.</summary>
    /// <returns>The directory containing the solution file.</returns>
    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found above the test output directory.");
    }

    /// <summary>Upper-cases attribute values and records which elements were visited.</summary>
    private sealed class UpperCasingRewriter
    {
        /// <summary>The visits as <c>element:position:attribute</c> entries.</summary>
        private readonly StringBuilder _seen = new();

        /// <summary>Gets the comma-separated visits.</summary>
        internal string Seen => _seen.ToString();

        /// <summary>Records the visit and upper-cases the value.</summary>
        /// <param name="element">The element being read.</param>
        /// <param name="name">The attribute name.</param>
        /// <param name="value">The value as written.</param>
        /// <returns>The upper-cased value.</returns>
        internal string Rewrite(XamlElement element, XamlName name, string value)
        {
            if (_seen.Length != 0)
            {
                _ = _seen.Append(',');
            }

            _ = _seen.Append(element.Name.LocalName).Append(':').Append(element.Parent is null ? "root" : "child").Append(':').Append(name.LocalName);
            return value.ToUpperInvariant();
        }
    }
}
