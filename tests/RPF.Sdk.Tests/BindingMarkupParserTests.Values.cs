// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks object-valued Binding policies and protected option delimiters.</summary>
public sealed partial class BindingMarkupParserTests
{
    /// <summary>Emits the same object-valued policies from markup and Binding object attributes.</summary>
    /// <param name="value">The XAML policy value.</param>
    /// <param name="expected">The generated expression.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing", "\"missing\"")]
    [Arguments("O'Brien", "\"O\\u0027Brien\"")]
    [Arguments("", "\"\"")]
    [Arguments("{}{literal}", "\"{literal}\"")]
    [Arguments("{x:Null}", "null!")]
    [Arguments("{StaticResource Backup}", "resources[\"Backup\"]")]
    public async Task ParseValuePoliciesInBothBindingForms(string value, string expected)
    {
        var markup = value.Length == 0 ? "''" : value;
        var expression = _parser.Parse(Attribute($"{{Binding Value, FallbackValue={markup}, TargetNullValue={markup}}}"), ResourceLookup);
        var escaped = System.Security.SecurityElement.Escape(value);
        var element = XamlDocument.Parse($"<Binding xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Path='Value' FallbackValue='{escaped}' TargetNullValue='{escaped}' />");
        var objectExpression = _parser.Parse(element, ResourceLookup, allowKey: false);

        await Assert.That(expression).Contains($"FallbackValue = {expected}");
        await Assert.That(expression).Contains($"TargetNullValue = {expected}");
        await Assert.That(objectExpression).IsEqualTo(expression);
    }

    /// <summary>Resolves the XAML language namespace instead of hard-coding the x prefix.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParseValuePolicyNullUsesDeclaredNamespace()
    {
        var element = XamlDocument.Parse("<Binding xmlns:q='http://schemas.microsoft.com/winfx/2006/xaml' TargetNullValue='{q:Null}' />");
        await Assert.That(_parser.Parse(element, ResourceLookup, allowKey: false)).Contains("TargetNullValue = null!");
    }

    /// <summary>Rejects unsupported nested policy markup with a source diagnostic.</summary>
    /// <param name="value">The unsupported value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("{DynamicResource Backup}")]
    [Arguments("{missing:Null}")]
    [Arguments("{StaticResource }")]
    [Arguments("{StaticResource {x:Type Button}}")]
    public async Task ParseInvalidValuePolicyReportsSource(string value)
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute($"{{Binding Value, FallbackValue={value}}}"), ResourceLookup)).Throws<InvalidDataException>();
        await Assert.That(failure!.Message).Contains(DiagnosticPrefix);
        await Assert.That(failure.Message).Contains("Binding value policies");
    }

    /// <summary>Preserves delimiter characters inside quoted string indexers.</summary>
    /// <param name="path">The protected path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Map['a,b'].City")]
    [Arguments("Map['a=b'].City")]
    [Arguments("Map['a}b'].City")]
    [Arguments("Map['a,b=c'].City")]
    public async Task ParseIndexerDelimitersPreservesPath(string path)
    {
        var expression = _parser.Parse(Attribute($"{{Binding {path}, FallbackValue=missing}}"), ResourceLookup);
        await Assert.That(expression).Contains($"Binding({XamlSyntax.Quote(path)})");
        await Assert.That(expression).Contains("FallbackValue = \"missing\"");
    }

    /// <summary>Preserves quoted scalar commas and equals signs without quote delimiters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParseQuotedValuePolicyPreservesSeparators()
    {
        var expression = _parser.Parse(Attribute("{Binding Value, FallbackValue='missing, please=retry'}"), ResourceLookup);
        await Assert.That(expression).Contains("FallbackValue = \"missing, please=retry\"");
    }

    /// <summary>Rejects incomplete indexers, quotes and trailing options before generating code.</summary>
    /// <param name="markup">The invalid binding text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("{Binding Map['a,b'}")]
    [Arguments("{Binding Map['a,b]}")]
    [Arguments("{Binding Value,}")]
    public async Task ParseUnbalancedOptionDelimitersReportsSource(string markup)
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute(markup), ResourceLookup)).Throws<InvalidDataException>();
        await Assert.That(failure!.Message).Contains(DiagnosticPrefix);
    }
}
