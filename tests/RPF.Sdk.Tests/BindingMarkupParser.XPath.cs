// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks XPath options in ordinary binding markup.</summary>
public sealed partial class BindingMarkupParserTests
{
    /// <summary>Preserves an XPath expression in both Binding syntaxes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XPathIsEmittedForMarkupAndObjectForms()
    {
        var markup = _parser.Parse(Attribute("{Binding Path=InnerText, XPath=/root/item[2]}"), ResourceLookup);
        var element = XamlDocument.Parse("<Binding Path='InnerText' XPath='/root/item[2]' />");
        var objectExpression = _parser.Parse(element, ResourceLookup, allowKey: false);

        await Assert.That(markup).IsEqualTo(objectExpression);
        await Assert.That(markup).Contains("XPath = \"/root/item[2]\"");
    }

    /// <summary>Preserves commas and quotes inside a quoted XPath option.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XPathRetainsQuotedPredicate()
    {
        var markup = _parser.Parse(Attribute("{Binding Path=InnerText, XPath=\"/root/item[@id='a,b']\"}"), ResourceLookup);

        await Assert.That(markup).Contains("XPath = \"/root/item[@id=\\u0027a,b\\u0027]\"");
    }

    /// <summary>An omitted path differs from an explicitly empty path for XPath bindings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XPathPreservesOmittedPath()
    {
        var markup = _parser.Parse(Attribute("{Binding XPath=/root/item}"), ResourceLookup);
        var element = XamlDocument.Parse("<Binding XPath='/root/item' />");
        var objectExpression = _parser.Parse(element, ResourceLookup, allowKey: false);
        var explicitPath = _parser.Parse(XamlDocument.Parse("<Binding Path='' XPath='/root/item' />"), ResourceLookup, allowKey: false);

        await Assert.That(markup).IsEqualTo(objectExpression);
        await Assert.That(markup).Contains("new global::System.Windows.Data.Binding()");
        await Assert.That(explicitPath).Contains("new global::System.Windows.Data.Binding(\"\")");
    }
}
