// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Printing;
using System.Text;
using System.Xml;

namespace PrintTicketXml.Tests;

/// <summary>Exercises the same XML lifecycle against portable and genuine WPF tickets.</summary>
public sealed class PrintTicketTests
{
    /// <summary>The canonical framework namespace.</summary>
    private const string FrameworkNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";

    /// <summary>Empty tickets expose independent writable XML streams at position zero.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task EmptyTicketStreamsAreIndependent()
    {
        var ticket = new PrintTicket();
        await using var first = ticket.GetXmlStream();
        await using var second = ticket.GetXmlStream();
        await Assert.That(first.Position).IsEqualTo(0);
        await Assert.That(first.CanWrite).IsTrue();
        await Assert.That(first.GetBuffer().Length >= first.Length).IsTrue();
        first.SetLength(0);
        await Assert.That(second.Length > 0).IsTrue();
        var document = new XmlDocument();
        document.Load(second);
        await Assert.That(document.DocumentElement!.LocalName).IsEqualTo("PrintTicket");
        await Assert.That(document.DocumentElement.NamespaceURI).IsEqualTo(FrameworkNamespace);
        await Assert.That(document.DocumentElement.GetAttribute("version")).IsEqualTo("1");
    }

    /// <summary>Input streams are consumed and kept open; private XML survives cloning.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task InputAndPrivateXmlSurviveClone()
    {
        const string PrivateXml = "<private xmlns='urn:rpf:test' value='preserved'><child /></private>";
        await using var input = XmlInput("1", PrivateXml);
        var ticket = new PrintTicket(input);
        await Assert.That(input.CanRead).IsTrue();
        await Assert.That(input.Position).IsEqualTo(input.Length);
        var clone = ticket.Clone();
        await Assert.That(ReferenceEquals(ticket, clone)).IsFalse();
        await using var output = clone.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        await Assert.That(document.GetElementsByTagName("private", "urn:rpf:test").Count).IsEqualTo(1);
        await Assert.That(document.DocumentElement!.GetNamespaceOfPrefix("psk0000")).IsEqualTo("http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords");
    }

    /// <summary>Saving starts at the caller position and leaves the stream open and advanced.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task SavePreservesCallerStreamOwnership()
    {
        var ticket = new PrintTicket();
        await using var output = new MemoryStream();
        const byte Sentinel = 42;
        output.WriteByte(Sentinel);
        ticket.SaveTo(output);
        await Assert.That(output.Position).IsEqualTo(output.Length);
        await Assert.That(output.CanWrite).IsTrue();
        await Assert.That(output.ToArray()[0]).IsEqualTo(Sentinel);
        output.Position = 1;
        var restored = new PrintTicket(output);
        await using var xml = restored.GetXmlStream();
        await Assert.That(xml.Length > 0).IsTrue();
    }

    /// <summary>Invalid versions are rejected at construction time.</summary>
    /// <param name="version">The invalid version.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    [Arguments("")]
    [Arguments("0")]
    [Arguments("2")]
    [Arguments("not-a-number")]
    public async Task InvalidVersionsAreRejected(string version)
    {
        await using var input = XmlInput(version, string.Empty);
        await Assert.That(() => new PrintTicket(input)).Throws<FormatException>();
        await Assert.That(input.CanRead).IsTrue();
    }

    /// <summary>Only recognized root children require names; nested validation is deferred.</summary>
    /// <param name="child">The invalid root child.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    [Arguments("<psf:Feature />")]
    [Arguments("<psf:ParameterInit />")]
    [Arguments("<psf:Property />")]
    [Arguments("<psf:Option name='anything' />")]
    public async Task InvalidRootChildrenAreRejected(string child)
    {
        await using var input = XmlInput("1", child);
        await Assert.That(() => new PrintTicket(input)).Throws<FormatException>();
    }

    /// <summary>Malformed nested feature contents are preserved rather than eagerly rejected.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task NestedFeatureValidationIsDeferred()
    {
        await using var input = XmlInput("1.0", "<psf:Feature name='unknown'><psf:Unsupported /></psf:Feature>");
        var ticket = new PrintTicket(input);
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        await Assert.That(document.GetElementsByTagName("Unsupported", FrameworkNamespace).Count).IsEqualTo(1);
    }

    /// <summary>Parser errors retain the XML exception as their cause.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task MalformedXmlIsWrapped()
    {
        await using var input = new MemoryStream("<broken>"u8.ToArray());
        var exception = await Assert.That(() => new PrintTicket(input)).Throws<FormatException>();
        await Assert.That(exception!.InnerException).IsTypeOf<XmlException>();
    }

    /// <summary>Both stream methods validate their null argument.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task NullStreamsAreRejected()
    {
        await Assert.That(static () => new PrintTicket(null!)).Throws<ArgumentNullException>();
        var ticket = new PrintTicket();
        await Assert.That(() => ticket.SaveTo(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a ticket document for a version and root content.</summary>
    /// <param name="version">The schema version.</param>
    /// <param name="content">The XML root content.</param>
    /// <returns>The input stream.</returns>
    private static MemoryStream XmlInput(string version, string content) =>
        new(Encoding.UTF8.GetBytes($"<psf:PrintTicket xmlns:psf='{FrameworkNamespace}' version='{version}'>{content}</psf:PrintTicket>"));
}
