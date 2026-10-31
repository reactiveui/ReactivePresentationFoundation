// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using MS.Internal;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that the internal content type parses valid strings into WPF's components and normalized form.</summary>
public sealed class ContentTypeInternalParityParsingTests
{
    /// <summary>A plain type and subtype, which the tests use as the input and the expected normalized form.</summary>
    private const string XmlType = "text/xml";

    /// <summary>A type and subtype with one parameter, in the normalized form that WPF writes.</summary>
    private const string XmlWithParameter = "text/xml ; a=b";

    /// <summary>A plain type and subtype splits into its components and keeps the original string.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeAndSubTypeSplitIntoComponents()
    {
        var contentType = new ContentType(XmlType);

        await Assert.That(contentType.TypeComponent).IsEqualTo("text");
        await Assert.That(contentType.SubTypeComponent).IsEqualTo("xml");
        await Assert.That(contentType.OriginalString).IsEqualTo(XmlType);
        await Assert.That(contentType.ToString()).IsEqualTo(XmlType);
        await Assert.That(ContentTypeInternalParityHelpers.ParameterPairs(contentType)).IsEmpty();
    }

    /// <summary>An empty string is valid, and it matches the shared empty content type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyStringIsValidAndMatchesTheEmptyInstance()
    {
        var contentType = new ContentType(string.Empty);

        await Assert.That(contentType.TypeComponent).IsEqualTo(string.Empty);
        await Assert.That(contentType.SubTypeComponent).IsEqualTo(string.Empty);
        await Assert.That(contentType.OriginalString).IsEqualTo(string.Empty);
        await Assert.That(contentType.ToString()).IsEqualTo(string.Empty);
        await Assert.That(ContentType.Empty.ToString()).IsEqualTo(string.Empty);
        await Assert.That(ContentType.Empty).IsSameReferenceAs(ContentType.Empty);
        await Assert.That(contentType.AreTypeAndSubTypeEqual(ContentType.Empty)).IsTrue();
    }

    /// <summary>The normalized string writes " ; " before each parameter, as WPF does, and the original string is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToStringWritesParametersWithWpfSeparatorsButOriginalStringIsUnchanged()
    {
        var contentType = new ContentType("text/xml;charset=utf-8");

        await Assert.That(contentType.ToString()).IsEqualTo("text/xml ; charset=utf-8");
        await Assert.That(contentType.OriginalString).IsEqualTo("text/xml;charset=utf-8");
    }

    /// <summary>The type and subtype keep their case, and the parameter name keeps its case too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeSubTypeAndParameterNameKeepTheirCase()
    {
        var contentType = new ContentType("TEXT/XML; Name=value");

        await Assert.That(contentType.TypeComponent).IsEqualTo("TEXT");
        await Assert.That(contentType.SubTypeComponent).IsEqualTo("XML");
        await Assert.That(contentType.ToString()).IsEqualTo("TEXT/XML ; Name=value");
    }

    /// <summary>Parameters are enumerated in the order they were given, and the normalized string keeps that order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParametersKeepTheirInsertionOrder()
    {
        var contentType = new ContentType("text/xml; b=2; a=1");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("b=2|a=1");
        await Assert.That(contentType.ToString()).IsEqualTo("text/xml ; b=2 ; a=1");
    }

    /// <summary>Linear white space before the semicolon is trimmed from the subtype.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhiteSpaceBeforeSemicolonIsTrimmed()
    {
        var contentType = new ContentType(XmlWithParameter);

        await Assert.That(contentType.SubTypeComponent).IsEqualTo("xml");
        await Assert.That(contentType.ToString()).IsEqualTo(XmlWithParameter);
    }

    /// <summary>Extra linear white space around parameter pairs is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhiteSpaceAroundParameterPairsIsIgnored()
    {
        var contentType = new ContentType("text/xml;  a=b ;c=d");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("a=b|c=d");
    }

    /// <summary>A carriage return and line feed pair is accepted between the semicolon and the parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CarriageReturnLineFeedPairIsAccepted()
    {
        var contentType = new ContentType("text/xml;\r\n a=b");

        await Assert.That(contentType.ToString()).IsEqualTo(XmlWithParameter);
    }

    /// <summary>A token value ends at the next semicolon, or at linear white space before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TokenValueEndsAtTheNextSemicolon()
    {
        var contentType = new ContentType("text/xml; a=b; c=d");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("a=b|c=d");
    }

    /// <summary>A quoted value keeps its quotes in the parameter value and in the normalized string.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QuotedValueKeepsItsQuotes()
    {
        var contentType = new ContentType("text/xml; name=\"a b\"");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("name=\"a b\"");
        await Assert.That(contentType.ToString()).IsEqualTo("text/xml ; name=\"a b\"");
    }

    /// <summary>An escaped quote does not end a quoted value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapedQuoteDoesNotEndQuotedValue()
    {
        var contentType = new ContentType("text/xml; name=\"a\\\"b\"");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("name=\"a\\\"b\"");
    }

    /// <summary>An empty quoted value is valid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyQuotedValueIsValid()
    {
        var contentType = new ContentType("text/xml; name=\"\"");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("name=\"\"");
    }

    /// <summary>A quoted value may be followed by a semicolon and another pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QuotedValueFollowedBySemicolonParses()
    {
        var contentType = new ContentType("text/xml; a=\"b\"; c=d");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("a=\"b\"|c=d");
    }

    /// <summary>Parameter names are compared case-sensitively, so names that differ only by case are both kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParameterNamesDifferingOnlyByCaseAreBothKept()
    {
        var contentType = new ContentType("text/xml; a=b; A=c");

        await Assert.That(contentType.ToString()).IsEqualTo("text/xml ; a=b ; A=c");
    }

    /// <summary>Linear white space such as a tab is accepted inside a quoted value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinearWhiteSpaceInsideQuotedValueIsAccepted()
    {
        var contentType = new ContentType("text/xml; a=\"b\tc\"");

        await Assert.That(string.Join("|", ContentTypeInternalParityHelpers.ParameterPairs(contentType))).IsEqualTo("a=\"b\tc\"");
    }
}
