// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks parsing and diagnostics for XAML Binding markup.</summary>
public sealed partial class BindingMarkupParserTests
{
    /// <summary>The resource lookup format used by these parser checks.</summary>
    private const string ResourceLookup = "resources[{0}]";

    /// <summary>The source location prefix expected in parser diagnostics.</summary>
    private const string DiagnosticPrefix = "View.xaml(2,";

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

    /// <summary>Verifies WPF validation switches survive generated binding initializers.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task ParseValidationOptionsEmitsBooleanInitializers()
    {
        var attribute = Attribute("{Binding Value, ValidatesOnExceptions=True, ValidatesOnDataErrors=true, ValidatesOnNotifyDataErrors=False, NotifyOnValidationError=TRUE}");
        var expression = _parser.Parse(attribute, ResourceLookup);
        await Assert.That(expression).Contains("ValidatesOnExceptions = true");
        await Assert.That(expression).Contains("ValidatesOnDataErrors = true");
        await Assert.That(expression).Contains("ValidatesOnNotifyDataErrors = false");
        await Assert.That(expression).Contains("NotifyOnValidationError = true");
    }

    /// <summary>Verifies direct-source selection retains the declared CollectionViewSource member path.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task ParseDirectCollectionViewSourcePreservesDeclaredPath()
    {
        var attribute = Attribute("{Binding Path=View, Source={StaticResource Grouped}, BindsDirectlyToSource=True}");
        var expression = _parser.Parse(attribute, ResourceLookup);

        await Assert.That(expression).Contains("Binding(\"View\")");
        await Assert.That(expression).Contains("Source = resources[\"Grouped\"]");
        await Assert.That(expression).Contains("BindsDirectlyToSource = true");
        await Assert.That(expression).DoesNotContain("View.View");
    }

    /// <summary>Verifies direct-source selection rejects non-Boolean values at the source location.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task ParseInvalidDirectSourceOptionReportsSourceDiagnostic()
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute("{Binding Value, BindsDirectlyToSource=Sometimes}"), ResourceLookup)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();

        await Assert.That(exception.Message).Contains(DiagnosticPrefix);
        await Assert.That(exception.Message).Contains("requires True or False");
    }

    /// <summary>Verifies invalid validation switches produce source-located diagnostics.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task ParseInvalidValidationOptionReportsSourceDiagnostic()
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute("{Binding Value, ValidatesOnExceptions=Sometimes}"), ResourceLookup)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains(DiagnosticPrefix);
        await Assert.That(exception.Message).Contains("requires True or False");
    }

    /// <summary>Checks that each shared relative source mode survives generated C#.</summary>
    /// <param name="mode">The source mode.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("Self")]
    [Arguments("TemplatedParent")]
    [Arguments("PreviousData")]
    public async Task ParseSharedRelativeSourceModes(string mode)
    {
        var expression = _parser.Parse(Attribute($"{{Binding Width, RelativeSource={{RelativeSource {mode}}}}}"), ResourceLookup);
        await Assert.That(expression).Contains($"RelativeSourceMode.{mode}");
        expression = _parser.Parse(Attribute($"{{Binding Width, RelativeSource={{RelativeSource Mode={mode}}}}}"), ResourceLookup);
        await Assert.That(expression).Contains($"RelativeSourceMode.{mode}");
    }

    /// <summary>Resolves ancestor types in nested markup and supplies the nearest default level.</summary>
    /// <param name="relative">The relative-source extension.</param>
    /// <param name="level">The expected ancestor occurrence.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("FindAncestor, AncestorType={x:Type Border}, AncestorLevel=2", 2)]
    [Arguments("Mode=FindAncestor, AncestorType={x:Type Border}", 1)]
    [Arguments("AncestorType={x:Type Border}, AncestorLevel=1", 1)]
    public async Task ParseNestedAncestorType(string relative, int level)
    {
        var expression = _parser.Parse(Attribute($"{{Binding Width, RelativeSource={{RelativeSource {relative}}}}}"), ResourceLookup);
        await Assert.That(expression).Contains($"RelativeSourceMode.FindAncestor, typeof(global::System.Windows.Controls.Border), {level})");
    }

    /// <summary>Preserves actual whitespace separators and resolves an application CLR ancestor.</summary>
    /// <param name="relative">The complete relative extension.</param>
    /// <param name="expected">The generated mode or type.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("{RelativeSource\tSelf}", "RelativeSourceMode.Self")]
    [Arguments("{RelativeSource,PreviousData}", "RelativeSourceMode.PreviousData")]
    [Arguments("{RelativeSource\nMode=FindAncestor, AncestorType={x:Type local:Owner}}", "typeof(global::BindingMarkupFixture.Owner)")]
    public async Task ParseRelativeWhitespaceAndLocalType(string relative, string expected)
    {
        var source = Attribute("{Binding Width}");

        // XML attribute normalization would turn the tab and newline into spaces, so the value is set after parsing.
        var attribute = new XamlAttribute
        {
            Name = source.Name,
            Value = $"{{Binding Width, RelativeSource={relative}}}",
            Parent = source.Parent,
            LineNumber = source.LineNumber,
            LinePosition = source.LinePosition,
        };
        await Assert.That(_parser.Parse(attribute, ResourceLookup)).Contains(expected);
    }

    /// <summary>Rejects malformed ancestor options with a source-located diagnostic.</summary>
    /// <param name="relative">The invalid relative extension.</param>
    /// <param name="detail">The diagnostic detail.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("FindAncestor", "requires an AncestorType")]
    [Arguments("FindAncestor, AncestorType={x:Type Border}, AncestorLevel=0", "positive integer")]
    [Arguments("FindAncestor, AncestorType={x:Type Border}, AncestorLevel=2147483648", "positive integer")]
    [Arguments("FindAncestor, Mode=FindAncestor, AncestorType={x:Type Border}", "duplicate Mode")]
    [Arguments("Self, Extra=1", "Unsupported RelativeSource option")]
    [Arguments("FindAncestor, AncestorType={StaticResource Wrong}", "valid x:Type")]
    [Arguments("FindAncestor, AncestorType={x:Type missing:Owner}", "unknown XML namespace")]
    [Arguments("FindAncestor, AncestorType={x:Type Border, Extra}", "valid XML type name")]
    [Arguments("FindAncestor, AncestorType={x:Types Border}", "valid x:Type")]
    public async Task ParseInvalidRelativeSourceOptions(string relative, string detail)
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute($"{{Binding Width, RelativeSource={{RelativeSource {relative}}}}}"), ResourceLookup)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains(DiagnosticPrefix);
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Verifies converter resources use the supplied lookup and converter parameters remain strings.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseConverterOptionsUsesResourceLookupAndStringParameter()
    {
        var attribute = Attribute("{Binding Value, Converter={StaticResource Format}, ConverterParameter=currency}");
        var expression = _parser.Parse(attribute, ResourceLookup);
        await Assert.That(expression).Contains("Converter = (global::System.Windows.Data.IValueConverter)(resources[\"Format\"])");
        await Assert.That(expression).Contains("ConverterParameter = \"currency\"");
    }

    /// <summary>Verifies composite string formats survive markup and object Binding forms.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ParseStringFormatPreservesCompositeFormat()
    {
        var markupExpression = _parser.Parse(Attribute("{Binding Value, StringFormat=Source: {0}}"), ResourceLookup);
        var element = XamlDocument.Parse(
            "<Binding xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Path='Value' StringFormat='Currency: {0:N2}' />");
        var elementExpression = _parser.Parse(element, ResourceLookup, allowKey: false);

        await Assert.That(markupExpression).Contains("StringFormat = \"Source: {0}\"");
        await Assert.That(elementExpression).Contains("StringFormat = \"Currency: {0:N2}\"");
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
        await Assert.That(exception.Message).Contains(DiagnosticPrefix);
        await Assert.That(exception.Message).Contains(diagnostic);
    }

    /// <summary>Creates a line-numbered XAML attribute carrying the provided markup text.</summary>
    /// <param name="value">The markup extension text.</param>
    /// <returns>The source attribute.</returns>
    private static XamlAttribute Attribute(string value)
    {
        var escaped = System.Security.SecurityElement.Escape(value);
        var source = $"""
            <Root xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' xmlns:local='clr-namespace:BindingMarkupFixture'>
              <TextBlock Text='{escaped}' />
            </Root>
            """;
        var root = XamlDocument.Parse(source);
        return root.Elements()[0].Attribute("Text")!;
    }
}
