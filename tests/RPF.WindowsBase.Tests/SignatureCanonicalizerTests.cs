// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Compares the managed Canonical XML writer with the platform implementation and with Canonical XML 1.0 rules.</summary>
public sealed class SignatureCanonicalizerTests
{
    /// <summary>The nesting depth that would overflow a recursive writer.</summary>
    private const int DeepNesting = 20_000;

    /// <summary>Gets documents that exercise whitespace, namespaces, attributes, escapes and top-level nodes.</summary>
    /// <returns>The document sources.</returns>
    public static IEnumerable<string> Documents()
    {
        yield return "<?pi before   data ?><!--c0--><doc>Hello, world!<!-- Comment 1 --></doc><?pi-without-data     ?><!-- Comment 2 -->";
        yield return "<doc>\n   <clean>   </clean>\n   <dirty>   A   B   </dirty>\n   <mixed>\n      A\n      <clean>   </clean>\n      B\n   </mixed>\n</doc>";
        yield return "<doc>\n   <e1   />\n   <e2   ></e2>\n   <e3   name = \"elem3\"   id=\"elem3\"   />\n"
            + "   <e5 a:attr=\"out\" b:attr=\"sorted\" attr2=\"all\" attr=\"I'm\"\n      xmlns:b=\"http://www.ietf.org\"\n"
            + "      xmlns:a=\"http://www.w3.org\"\n      xmlns=\"http://example.org\"/>\n"
            + "   <e6 xmlns=\"\" xmlns:a=\"http://www.w3.org\">\n      <e7 xmlns=\"http://www.ietf.org\">\n"
            + "         <e8 xmlns=\"\" xmlns:a=\"http://www.w3.org\">\n            <e9 xmlns=\"\" xmlns:a=\"http://www.ietf.org\"/>\n"
            + "         </e8>\n      </e7>\n   </e6>\n</doc>";
        yield return "<doc>\n   <text>First line&#x0d;&#10;Second line</text>\n   <value>&#x32;</value>\n"
            + "   <compute><![CDATA[value>\"0\" && value<\"10\" ?\"valid\":\"error\"]]></compute>\n"
            + "   <compute expr='value>\"0\" &amp;&amp; value&lt;\"10\" ?\"valid\":\"error\"'>valid</compute>\n"
            + "   <norm attr=' &apos;   &#x20;&#13;&#xa;&#9;   &apos; '/>\n</doc>";
        yield return "<root xmlns:p=\"urn:p\" xmlns=\"urn:d\" xml:lang=\"en\"><p:a p:x=\"1\" y=\"2\" xmlns:p=\"urn:p\"/>"
            + "<b xmlns:q=\"urn:q\" q:z=\"3\"><c xmlns=\"urn:d\" xmlns:p=\"urn:other\"/></b></root>";
        yield return "<a xmlns=\"urn:x\"><b xmlns=\"\"><c/></b></a>";
        yield return "<doc>© € 😀 &#x1F600; &lt;&gt;&amp;</doc>";
    }

    /// <summary>The managed writer produces the bytes of the platform transform for whole documents.</summary>
    /// <param name="xml">The document.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [MethodDataSource(nameof(Documents))]
    public async Task MatchesPlatformCanonicalXml(string xml)
    {
        foreach (var comments in new[] { false, true })
        {
            var expected = PlatformCanonicalize(xml, comments);
            var actual = Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(Encoding.UTF8.GetBytes(xml), comments));
            await Assert.That(actual).IsEqualTo(expected);
        }
    }

    /// <summary>Attributes sort by namespace and name, declarations by prefix, and escapes follow the specification.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SortsAndEscapes()
    {
        var xml = "<a b=\"1&#9;&#10;&#13;&quot;&lt;&gt;&amp;\" a=\"2\" xmlns:z=\"u\" xmlns=\"d\">&gt;&#13;&lt;&amp;\"</a>"u8.ToArray();
        var actual = Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(xml, false));
        await Assert.That(actual).IsEqualTo("<a xmlns=\"d\" xmlns:z=\"u\" a=\"2\" b=\"1&#x9;&#xA;&#xD;&quot;&lt;>&amp;\">&gt;&#xD;&lt;&amp;\"</a>");
    }

    /// <summary>Entities are expanded and the document type declaration is dropped.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ExpandsInternalEntities()
    {
        var xml = "<!DOCTYPE doc [<!ENTITY e \"value\">]><doc a=\"&e;\">&e;</doc>"u8.ToArray();
        var actual = Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(xml, false));
        await Assert.That(actual).IsEqualTo("<doc a=\"value\">value</doc>");
    }

    /// <summary>Any encoding the XML reader detects is converted to UTF-8.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ConvertsDetectedEncodingToUtf8()
    {
        var utf16 = new UnicodeEncoding(false, true);
        var body = utf16.GetBytes("<?xml version=\"1.0\" encoding=\"utf-16\"?>\n<a>é</a>\n");
        var bytes = new byte[utf16.Preamble.Length + body.Length];
        utf16.Preamble.CopyTo(bytes);
        body.CopyTo(bytes, utf16.Preamble.Length);
        await Assert.That(SignatureCanonicalizer.Canonicalize(bytes, false)).IsEquivalentTo("<a>é</a>"u8.ToArray());
    }

    /// <summary>An element carries the namespace declarations and xml attributes it inherits but not an empty default namespace.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SubtreeInheritsContext()
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<root xmlns=\"urn:d\" xmlns:p=\"urn:p\" xml:lang=\"en\"><x xmlns=\"\" xml:lang=\"de\"><y/></x></root>");
        var x = (XmlElement)document.DocumentElement!.FirstChild!;
        var y = (XmlElement)x.FirstChild!;
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(x, false))).IsEqualTo("<x xmlns:p=\"urn:p\" xml:lang=\"de\"><y></y></x>");
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(y, false))).IsEqualTo("<y xmlns:p=\"urn:p\" xml:lang=\"de\"></y>");
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(document.DocumentElement, false)))
            .IsEqualTo("<root xmlns=\"urn:d\" xmlns:p=\"urn:p\" xml:lang=\"en\"><x xmlns=\"\" xml:lang=\"de\"><y></y></x></root>");
    }

    /// <summary>A DOM built in memory canonicalizes as its serialized form, and a subtree inherits the namespaces its ancestors only imply.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SynthesizedNamespacesMatchSerializedForm()
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        var root = document.CreateElement("p", "root", "urn:p");
        _ = document.AppendChild(root);
        var child = document.CreateElement("child", "urn:d");
        var attribute = document.CreateAttribute("q", "x", "urn:q");
        attribute.Value = "1";
        _ = child.SetAttributeNode(attribute);
        var plain = document.CreateElement("plain", string.Empty);
        _ = child.AppendChild(plain);
        _ = root.AppendChild(child);
        var serialized = PlatformCanonicalize(document.OuterXml, false);
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(document, false))).IsEqualTo(serialized);
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(child, false)))
            .IsEqualTo("<child xmlns=\"urn:d\" xmlns:p=\"urn:p\" xmlns:q=\"urn:q\" q:x=\"1\"><plain xmlns=\"\"></plain></child>");
    }

    /// <summary>Whitespace around the root element is dropped and comments are separated from it by line feeds.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SeparatesTopLevelNodes()
    {
        var xml = "<?xml version=\"1.0\"?>\n  <!--a-->  <?t d?>\n<r/>\n<!--b-->\n"u8.ToArray();
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(xml, true)))
            .IsEqualTo("<!--a-->\n<?t d?>\n<r></r>\n<!--b-->");
        await Assert.That(Encoding.UTF8.GetString(SignatureCanonicalizer.Canonicalize(xml, false)))
            .IsEqualTo("<?t d?>\n<r></r>");
    }

    /// <summary>Deeply nested documents canonicalize without recursion.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DeepNestingDoesNotOverflowTheStack()
    {
        var builder = new StringBuilder(DeepNesting * "<a></a>".Length);
        for (var index = 0; index < DeepNesting; index++)
        {
            _ = builder.Append("<a>");
        }

        for (var index = 0; index < DeepNesting; index++)
        {
            _ = builder.Append("</a>");
        }

        var canonical = SignatureCanonicalizer.Canonicalize(Encoding.UTF8.GetBytes(builder.ToString()), false);
        await Assert.That(canonical.Length).IsEqualTo(DeepNesting * "<a></a>".Length);
    }

    /// <summary>Malformed XML is rejected rather than canonicalized.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RejectsMalformedXml()
    {
        await Assert.That(static () => SignatureCanonicalizer.Canonicalize("<a><b></a>"u8.ToArray(), false)).Throws<XmlException>();
        await Assert.That(static () => SignatureCanonicalizer.Canonicalize(""u8.ToArray(), false)).Throws<XmlException>();
    }

    /// <summary>Canonicalizes a document with the platform transform.</summary>
    /// <param name="xml">The document.</param>
    /// <param name="comments">Whether comments are kept.</param>
    /// <returns>The canonical text.</returns>
    private static string PlatformCanonicalize(string xml, bool comments)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        var transform = new XmlDsigC14NTransform(comments);
        transform.LoadInput(document);
        using var output = (Stream)transform.GetOutput(typeof(Stream));
        using var reader = new StreamReader(output, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
