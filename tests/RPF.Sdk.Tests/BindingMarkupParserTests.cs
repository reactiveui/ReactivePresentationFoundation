// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks parsing and diagnostics for XAML Binding markup.</summary>
public sealed class BindingMarkupParserTests
{
    /// <summary>The resource lookup format used by these parser checks.</summary>
    private const string ResourceLookup = "resources[{0}]";

    /// <summary>The source-located diagnostic helper.</summary>
    private readonly XamlSyntax _syntax = new("View.xaml");

    /// <summary>The binding parser under test.</summary>
    private readonly BindingMarkupParser _parser;

    /// <summary>Initializes a new instance of the <see cref="BindingMarkupParserTests"/> class.</summary>
    public BindingMarkupParserTests() => _parser = new(_syntax);

    /// <summary>Verifies simple path markup retains the established generated expression.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseSimplePathPreservesGeneratedExpression()
    {
        var expression = _parser.Parse(Attribute("{Binding Title}"), ResourceLookup);
        await Assert.That(expression).IsEqualTo("new global::System.Windows.Data.Binding(\"Title\")");
    }

    /// <summary>Verifies omitted and dot paths select the whole binding source.</summary>
    /// <param name="markup">The whole-source binding markup.</param>
    /// <param name="expected">The generated expression.</param>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    [Arguments("{Binding}", "new global::System.Windows.Data.Binding(\"\")")]
    [Arguments("{Binding Mode=OneWay}", "new global::System.Windows.Data.Binding(\"\") { Mode = global::System.Windows.Data.BindingMode.OneWay }")]
    [Arguments("{Binding .}", "new global::System.Windows.Data.Binding(\".\")")]
    [Arguments("{Binding Path=.}", "new global::System.Windows.Data.Binding(\".\")")]
    public async Task ParseWholeSourceBindings(string markup, string expected)
    {
        var expression = _parser.Parse(Attribute(markup), ResourceLookup);
        await Assert.That(expression).IsEqualTo(expected);
    }

    /// <summary>Verifies binding options and nested relative-source markup produce an initializer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseOptionsAndNestedMarkupEmitsBindingInitializer()
    {
        var attribute = Attribute("{Binding Path=Customer.Name, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged, RelativeSource={RelativeSource TemplatedParent}}");
        var expression = _parser.Parse(attribute, ResourceLookup);
        await Assert.That(expression).Contains("Binding(\"Customer.Name\")");
        await Assert.That(expression).Contains("BindingMode.TwoWay");
        await Assert.That(expression).Contains("UpdateSourceTrigger.PropertyChanged");
        await Assert.That(expression).Contains("RelativeSourceMode.TemplatedParent");
    }

    /// <summary>Verifies converter resources use the supplied lookup and converter parameters remain strings.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseConverterOptionsUsesResourceLookupAndStringParameter()
    {
        var attribute = Attribute("{Binding Value, Converter={StaticResource Format}, ConverterParameter=currency}");
        var expression = _parser.Parse(attribute, ResourceLookup);
        await Assert.That(expression).Contains("Converter = (global::System.Windows.Data.IValueConverter)resources[\"Format\"]");
        await Assert.That(expression).Contains("ConverterParameter = \"currency\"");
    }

    /// <summary>Verifies invalid binding options report the original XAML file and line.</summary>
    /// <param name="markup">The malformed binding markup.</param>
    /// <param name="diagnostic">The diagnostic detail to expect.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("{Binding Value, Mode=Sometimes}", "Unsupported Binding Mode")]
    [Arguments("{Binding Value, Extra=1}", "Unsupported Binding option")]
    [Arguments("{Binding Value, RelativeSource={RelativeSource TemplatedParent}", "unbalanced braces")]
    public async Task ParseInvalidMarkupReportsSourceDiagnostic(string markup, string diagnostic)
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute(markup), ResourceLookup)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("View.xaml(2,");
        await Assert.That(exception.Message).Contains(diagnostic);
    }

    /// <summary>Creates a line-numbered XAML attribute carrying the provided markup text.</summary>
    /// <param name="value">The markup extension text.</param>
    /// <returns>The source attribute.</returns>
    private static XAttribute Attribute(string value)
    {
        var escaped = System.Security.SecurityElement.Escape(value);
        var source = $"<Root xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>\n  <TextBlock Text='{escaped}' />\n</Root>";
        var root = XElement.Parse(source, LoadOptions.SetLineInfo);
        return root.Element(XName.Get("TextBlock", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"))!.Attribute("Text")!;
    }
}
