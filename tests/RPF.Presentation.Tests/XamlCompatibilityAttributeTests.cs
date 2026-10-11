// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies compatibility attribute dispatch and deferred scope validation.</summary>
public sealed class XamlCompatibilityAttributeTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The runtime fixture namespace.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The location of the first failing attribute.</summary>
    private const int FirstAttributeLine = 3;

    /// <summary>The location of the last attribute during deferred verification.</summary>
    private const int LastAttributeLine = 4;

    /// <summary>Rejects unknown compatibility attributes at their physical source location.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownCompatibilityAttributeIsRejected()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  mc:Unknown="value" />
            """;
        XmlException error = ReadError(markup);
        await Assert.That(error.LineNumber).IsEqualTo(FirstAttributeLine);
    }

    /// <summary>Checks declarations in source order before evaluating scope constraints.</summary>
    /// <param name="first">The first invalid compatibility attribute.</param>
    /// <param name="second">The second invalid compatibility attribute.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements", "MustUnderstand")]
    [Arguments("MustUnderstand", "PreserveElements")]
    public async Task InvalidDeclarationsFailInSourceOrder(string first, string second)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  mc:{first}="missing:Name"
                                  mc:{second}="missing:Name" />
            """;
        XmlException error = ReadError(markup);
        await Assert.That(error.LineNumber).IsEqualTo(FirstAttributeLine);
    }

    /// <summary>Defers ProcessContent scope verification until all attributes have been parsed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessContentScopeErrorUsesFinalAttributeLocation()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}" xmlns:u="urn:rpf:compatibility:unknown"
                                  mc:ProcessContent="u:Name"
                                  xml:lang="en" />
            """;
        XmlException error = ReadError(markup);
        await Assert.That(error.LineNumber).IsEqualTo(LastAttributeLine);
    }

    /// <summary>Exposes unknown attributes when compatibility processing is disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipModeExposesUnknownCompatibilityAttribute()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" mc:Unknown="value" />
            """;
        using var reader = new XamlXmlReader(new StringReader(markup), new XamlXmlReaderSettings { SkipXmlCompatibilityProcessing = true });
        bool found = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember && reader.Member.Name == "Unknown" && reader.Member.IsDirective)
            {
                found = true;
            }
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Reads an invalid document and retains its XML error.</summary>
    /// <param name="markup">The XML XAML document.</param>
    /// <returns>The compatibility exception.</returns>
    private static XmlException ReadError(string markup)
    {
        try
        {
            using var reader = new XamlXmlReader(new StringReader(markup));
            while (!reader.IsEof)
            {
                _ = reader.Read();
            }
        }
        catch (XmlException error)
        {
            return error;
        }

        throw new InvalidOperationException("The invalid compatibility declaration was accepted.");
    }
}
