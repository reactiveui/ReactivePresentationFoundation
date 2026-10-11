// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using RPF.Presentation.Tests.AttributeTextFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies XML attribute text normalization and the Glyphs UnicodeString exception.</summary>
public sealed class XamlAttributeTextTests
{
    /// <summary>The fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The CLR namespace URI for attribute fixtures.</summary>
    private const string AttributeFixtureNamespace = "clr-namespace:RPF.Presentation.Tests.AttributeTextFixtures;assembly=RPF.Presentation.Tests";

    /// <summary>The value retained by ordinary attribute text after CR removal.</summary>
    private const string NormalizedAttributeText = "ab\nc\td";

    /// <summary>The normalized value returned by the test markup extension.</summary>
    private const string NormalizedExtensionValue = "leftright";

    /// <summary>Verifies root and child attributes remove CR and retain referenced LF and tab.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootAndChildAttributesNormalizeReferencedWhitespace()
    {
        const string rootMarkup = $$"""
            <t:CompatibilityTextHost xmlns:t="{{FixtureNamespace}}" Text="a&#13;b&#10;c&#9;d" />
            """;
        const string childMarkup = $$"""
            <t:AttributeTextRoot xmlns:t="{{AttributeFixtureNamespace}}">
            <t:AttributeTextRoot.Child>
            <t:AttributeTextChild Text="a&#13;b&#10;c&#9;d" />
            </t:AttributeTextRoot.Child>
            </t:AttributeTextRoot>
            """;

        await Assert.That(ReadAttributeValue(rootMarkup, typeof(CompatibilityTextHost), nameof(CompatibilityTextHost.Text)))
            .IsEqualTo(NormalizedAttributeText);
        await Assert.That(ReadAttributeValue(childMarkup, typeof(AttributeTextChild), nameof(AttributeTextChild.Text)))
            .IsEqualTo(NormalizedAttributeText);
        await Assert.That(Transform<CompatibilityTextHost>(rootMarkup).Text).IsEqualTo(NormalizedAttributeText);
    }

    /// <summary>Verifies normalization can expose an escaped literal markup prefix.</summary>
    /// <param name="encodedValue">The attribute value with an explicit carriage return reference.</param>
    /// <param name="expected">The literal value after one escape is removed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("&#13;{}literal", "literal")]
    [Arguments("&#13;{}{literal", "{literal")]
    [Arguments("&#13;{}{}literal", "{}literal")]
    public async Task LeadingCarriageReturnIsRemovedBeforeEscapedMarkupIsRead(string encodedValue, string expected)
    {
        string markup = $$"""
            <t:CompatibilityTextHost xmlns:t="{{FixtureNamespace}}" Text="{{encodedValue}}" />
            """;

        await Assert.That(ReadAttributeValue(markup, typeof(CompatibilityTextHost), nameof(CompatibilityTextHost.Text)))
            .IsEqualTo(expected);
        await Assert.That(Transform<CompatibilityTextHost>(markup).Text).IsEqualTo(expected);
    }

    /// <summary>Verifies normalization can expose markup extension syntax and normalizes its argument.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeadingCarriageReturnExposesMarkupExtensionAndNormalizesArgument()
    {
        const string markup = $$"""
            <t:AttributeTextRoot xmlns:t="{{AttributeFixtureNamespace}}">
            <t:AttributeTextRoot.Child>
            <t:AttributeTextChild Text="&#13;{t:AttributeText Value=left&#13;right}" />
            </t:AttributeTextRoot.Child>
            </t:AttributeTextRoot>
            """;
        const string rootMarkup = $$"""
            <t:CompatibilityTextHost xmlns:t="{{FixtureNamespace}}" xmlns:f="{{AttributeFixtureNamespace}}" Text="&#13;{f:AttributeText Value=left&#13;right}" />
            """;
        AttributeTextRoot result = Transform<AttributeTextRoot>(markup);

        await Assert.That(ReadAttributeValue(markup, typeof(AttributeTextExtension), nameof(AttributeTextExtension.Value)))
            .IsEqualTo(NormalizedExtensionValue);
        await Assert.That(result.Child.Text).IsEqualTo(NormalizedExtensionValue);
        await Assert.That(Transform<CompatibilityTextHost>(rootMarkup).Text).IsEqualTo(NormalizedExtensionValue);
    }

    /// <summary>Verifies the Glyphs UnicodeString member preserves CR while ordinary members remove it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphsUnicodeStringRetainsCarriageReturns()
    {
        const string markup = $$"""
            <t:Glyphs xmlns:t="{{AttributeFixtureNamespace}}" UnicodeString="a&#13;b" />
            """;
        const string escapedMarkup = $$"""
            <t:Glyphs xmlns:t="{{AttributeFixtureNamespace}}" UnicodeString="&#13;{}literal" />
            """;
        const string extensionMarkup = $$"""
            <t:Glyphs xmlns:t="{{AttributeFixtureNamespace}}" UnicodeString="&#13;{t:AttributeText Value=ignored}" />
            """;

        await Assert.That(ReadAttributeValue(markup, typeof(Glyphs), nameof(Glyphs.UnicodeString))).IsEqualTo("a\rb");
        await Assert.That(ReadAttributeValue(escapedMarkup, typeof(Glyphs), nameof(Glyphs.UnicodeString))).IsEqualTo("\r{}literal");
        await Assert.That(ReadAttributeValue(extensionMarkup, typeof(Glyphs), nameof(Glyphs.UnicodeString))).IsEqualTo("\r{t:AttributeText Value=ignored}");
    }

    /// <summary>Verifies the exception depends on the resolved declaring type name and exact member name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphsNameRuleAppliesToInheritedMemberOnly()
    {
        const string inheritedMarkup = $$"""
            <t:DerivedGlyphs xmlns:t="{{AttributeFixtureNamespace}}" UnicodeString="a&#13;b" />
            """;
        const string ordinaryMemberMarkup = $$"""
            <t:Glyphs xmlns:t="{{AttributeFixtureNamespace}}" Other="a&#13;b" />
            """;
        const string otherOwnerMarkup = $$"""
            <t:AttributeTextOtherOwner xmlns:t="{{AttributeFixtureNamespace}}" UnicodeString="a&#13;b" />
            """;

        await Assert.That(ReadAttributeValue(inheritedMarkup, typeof(Glyphs), nameof(Glyphs.UnicodeString))).IsEqualTo("a\rb");
        await Assert.That(ReadAttributeValue(ordinaryMemberMarkup, typeof(Glyphs), nameof(Glyphs.Other))).IsEqualTo("ab");
        await Assert.That(ReadAttributeValue(otherOwnerMarkup, typeof(AttributeTextOtherOwner), nameof(AttributeTextOtherOwner.UnicodeString))).IsEqualTo("ab");
    }

    /// <summary>Reads the value node for a member with the requested declaring CLR type.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <param name="declaringType">The expected member declaring type.</param>
    /// <param name="memberName">The expected member name.</param>
    /// <returns>The member's attribute value node.</returns>
    private static object? ReadAttributeValue(string markup, Type declaringType, string memberName)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        bool matchingMember = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember)
            {
                matchingMember = reader.Member.Name == memberName && reader.Member.DeclaringType.UnderlyingType == declaringType;
            }
            else if (matchingMember && reader.NodeType == XamlNodeType.Value)
            {
                return reader.Value;
            }
            else if (matchingMember && reader.NodeType == XamlNodeType.EndMember)
            {
                matchingMember = false;
            }
        }

        throw new InvalidOperationException($"The XAML reader did not produce the '{declaringType.Name}.{memberName}' attribute value.");
    }

    /// <summary>Transforms markup and returns the created root object.</summary>
    /// <typeparam name="T">The expected root object type.</typeparam>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The transformed root instance.</returns>
    private static T Transform<T>(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        while (reader.Read())
        {
            writer.WriteNode(reader);
        }

        return (T)writer.Result;
    }
}
