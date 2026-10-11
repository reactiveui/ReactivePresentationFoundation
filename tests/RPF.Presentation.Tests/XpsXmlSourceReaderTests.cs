// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the XPS source reader independently of schema validation and object loading.</summary>
public sealed class XpsXmlSourceReaderTests
{
    /// <summary>The UTF-8 encoding fixture name.</summary>
    private const string Utf8 = "utf8";

    /// <summary>The little-endian UTF-16 encoding fixture name.</summary>
    private const string Utf16LittleEndian = "utf16le";

    /// <summary>The big-endian UTF-16 encoding fixture name.</summary>
    private const string Utf16BigEndian = "utf16be";

    /// <summary>The UTF-32 encoding fixture name.</summary>
    private const string Utf32 = "utf32";

    /// <summary>The declaration name accepted for UTF-16.</summary>
    private const string Utf16Declaration = "utf-16";

    /// <summary>The minimal XML fixture.</summary>
    private const string RootMarkup = "<root/>";

    /// <summary>The internal reader's qualified type name.</summary>
#if WPF_REFERENCE
    private const string ReaderTypeName = "System.Windows.Documents.XpsSchemaValidator+XmlEncodingEnforcingTextReader";
#else
    private const string ReaderTypeName = "System.Windows.Documents.XpsXmlSourceReader";
#endif

    /// <summary>The internal reader's runtime type.</summary>
    private static readonly Type ReaderType = typeof(System.Windows.Markup.XamlReader).Assembly.GetType(ReaderTypeName, true)!;

    /// <summary>UTF-8 and both UTF-16 byte orders are supported with BOMs and exact declaration names.</summary>
    /// <param name="encodingName">The byte encoding fixture.</param>
    /// <param name="bom">Whether to prepend its BOM.</param>
    /// <param name="declaration">The declared encoding name, or null to omit the declaration.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Utf8, false, null)]
    [Arguments(Utf8, true, null)]
    [Arguments(Utf8, false, "utf-8")]
    [Arguments(Utf8, true, "UtF-8")]
    [Arguments(Utf16LittleEndian, true, null)]
    [Arguments(Utf16BigEndian, true, null)]
    [Arguments(Utf16LittleEndian, true, Utf16Declaration)]
    [Arguments(Utf16BigEndian, true, Utf16Declaration)]
    [Arguments(Utf16LittleEndian, false, "UTF-16")]
    [Arguments(Utf16BigEndian, false, Utf16Declaration)]
    public async Task SupportedEncodingCombinationsReadSuccessfully(string encodingName, bool bom, string? declaration)
    {
        await using MemoryStream source = Encode(encodingName, bom, Markup(declaration));
        using XmlReader reader = CreateSource(source);

        await Assert.That(ReadAll(reader)).IsNull();
        await Assert.That(reader.EOF).IsTrue();
    }

    /// <summary>The declaration itself is restricted even when the decoded encoding would be accepted.</summary>
    /// <param name="encodingName">The actual encoding fixture.</param>
    /// <param name="declaration">The disallowed declaration name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Utf16BigEndian, "utf-16BE")]
    [Arguments(Utf16LittleEndian, "unicode")]
    [Arguments(Utf8, "us-ascii")]
    [Arguments(Utf8, "iso-8859-1")]
    [Arguments(Utf32, "utf-32")]
    public async Task UnsupportedDeclarationNameFails(string encodingName, string declaration)
    {
        await using MemoryStream source = Encode(encodingName, true, Markup(declaration));
        using XmlReader reader = CreateSource(source);

        await Assert.That(ReadAll(reader)).IsTypeOf<FileFormatException>();
    }

    /// <summary>UTF-32 BOMs are rejected based on detected encoding even without a declaration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedDetectedEncodingFailsWithoutDeclaration()
    {
        await using MemoryStream source = Encode(Utf32, true, RootMarkup);
        using XmlReader reader = CreateSource(source);

        await Assert.That(ReadAll(reader)).IsTypeOf<FileFormatException>();
    }

    /// <summary>Declarations without an encoding attribute retain XML's UTF-8 default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclarationWithoutEncodingIsAccepted()
    {
        await using MemoryStream source = Encode(Utf8, false, $"<?xml version='1.0'?>{RootMarkup}");
        using XmlReader reader = CreateSource(source);

        await Assert.That(ReadAll(reader)).IsNull();
    }

    /// <summary>Both internal and external DTD declarations are prohibited before entity expansion.</summary>
    /// <param name="declaration">The DTD declaration.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<!DOCTYPE root [<!ENTITY value 'expanded'>]>")]
    [Arguments("<!DOCTYPE root SYSTEM 'file:///missing-xps-test.dtd'>")]
    public async Task DtdDeclarationsAreProhibited(string declaration)
    {
        await using MemoryStream source = Encode(Utf8, false, $"{declaration}<root>&value;</root>");
        using XmlReader reader = CreateSource(source);

        await Assert.That(ReadAll(reader)).IsTypeOf<XmlException>();
    }

    /// <summary>Normalization preserves character references while normalizing literal line ends and attributes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlNormalizationMatchesWpfSourceSettings()
    {
        await using MemoryStream source = Encode(Utf8, false, "<root a='one\r\ntwo\tthree'>&#13;\r\ntext</root>");
        using XmlReader reader = CreateSource(source);
        (string? attribute, string text) = ReadNormalizedValues(reader);

        await Assert.That(attribute).IsEqualTo("one two three");
        await Assert.That(text).IsEqualTo("\r\ntext");
    }

    /// <summary>Construction buffers source bytes without advancing a node, and closing owns the stream.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderBuffersSourceWithoutAdvancingNodeAndOwnsStream()
    {
        await using MemoryStream source = Encode(Utf8, false, RootMarkup);
        XmlReader reader = CreateSource(source);
        await Assert.That(source.Position).IsEqualTo(source.Length);
        await Assert.That(reader.ReadState).IsEqualTo(ReadState.Initial);
        await Assert.That(source.CanRead).IsTrue();
        reader.Close();

        await Assert.That(source.CanRead).IsFalse();
        reader.Close();
    }

    /// <summary>A failed read leaves ownership with the reader until it is closed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EncodingFailureDoesNotPrematurelyCloseSource()
    {
        await using MemoryStream source = Encode(Utf32, true, RootMarkup);
        XmlReader reader = CreateSource(source);
        await Assert.That(ReadAll(reader)).IsTypeOf<FileFormatException>();
        await Assert.That(source.CanRead).IsTrue();
        reader.Close();

        await Assert.That(source.CanRead).IsFalse();
    }

    /// <summary>Builds XML containing the requested declaration.</summary>
    /// <param name="declaration">The encoding declaration name.</param>
    /// <returns>The source XML fixture.</returns>
    private static string Markup(string? declaration) => declaration is null ? RootMarkup : $"<?xml version='1.0' encoding='{declaration}'?>{RootMarkup}";

    /// <summary>Reads normalized fixture values through the synchronous WPF reader contract.</summary>
    /// <param name="reader">The reader under test.</param>
    /// <returns>The normalized attribute and text values.</returns>
    private static (string? Attribute, string Text) ReadNormalizedValues(XmlReader reader)
    {
        _ = reader.MoveToContent();
        string? attribute = reader.GetAttribute("a");
        return (attribute, reader.ReadElementContentAsString());
    }

    /// <summary>Encodes a fixture with an optional BOM.</summary>
    /// <param name="encodingName">The encoding fixture name.</param>
    /// <param name="bom">Whether to emit a BOM.</param>
    /// <param name="markup">The XML fixture.</param>
    /// <returns>The owned byte stream positioned at its beginning.</returns>
    private static MemoryStream Encode(string encodingName, bool bom, string markup)
    {
        Encoding encoding = encodingName switch
        {
            Utf8 => new UTF8Encoding(bom),
            Utf16LittleEndian => new UnicodeEncoding(false, bom),
            Utf16BigEndian => new UnicodeEncoding(true, bom),
            Utf32 => new UTF32Encoding(false, bom),
            _ => throw new ArgumentException("Unknown encoding fixture.", nameof(encodingName)),
        };
        return new([.. encoding.GetPreamble(), .. encoding.GetBytes(markup)]);
    }

    /// <summary>Reads all XML nodes and returns any format or XML error.</summary>
    /// <param name="reader">The reader under test.</param>
    /// <returns>The failure, or null.</returns>
    private static Exception? ReadAll(XmlReader reader)
    {
        try
        {
            while (!reader.EOF)
            {
                _ = reader.Read();
            }

            return null;
        }
        catch (FileFormatException exception)
        {
            return exception;
        }
        catch (XmlException exception)
        {
            return exception;
        }
    }

    /// <summary>Creates the internal source reader through its trusted factory.</summary>
    /// <param name="stream">The source byte stream.</param>
    /// <returns>The encoding-enforcing reader.</returns>
    private static XmlTextReader CreateSource(Stream stream)
    {
#if WPF_REFERENCE
        XmlTextReader reader = (XmlTextReader)ReaderType.GetConstructor([typeof(Stream)])!.Invoke([stream]);
        reader.DtdProcessing = DtdProcessing.Prohibit;
        reader.Normalization = true;
        reader.XmlResolver = null;
        return reader;
#else
        return (XmlTextReader)ReaderType.GetMethod(nameof(CreateSource), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [stream])!;
#endif
    }
}
