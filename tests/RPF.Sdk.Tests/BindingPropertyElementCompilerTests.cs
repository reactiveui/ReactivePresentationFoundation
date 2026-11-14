// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks canonical Binding object elements and nested validation-rule collections.</summary>
public sealed class BindingPropertyElementCompilerTests
{
    /// <summary>Emits ordinary binding transfer options through property-element assignment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyElementEmitsTransferOptions()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text>
                <Binding Path="Value" Delay="125" NotifyOnSourceUpdated="True" NotifyOnTargetUpdated="False" />
              </TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("BindingTransfer.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Delay = 125");
        await Assert.That(generated).Contains("NotifyOnSourceUpdated = true");
        await Assert.That(generated).Contains("NotifyOnTargetUpdated = false");
        await Assert.That(generated).Contains(".SetBinding(\"Text\",");
    }

    /// <summary>Emits a dependency-property binding and preserves ordered custom rule construction.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementEmitsOrderedValidationRules()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:local="clr-namespace:BindingPropertyFixture">
              <TextBox.Text>
                <Binding Path="Age" Mode="TwoWay" UpdateSourceTrigger="Explicit" NotifyOnValidationError="True">
                  <Binding.ValidationRules>
                    <local:AgeRangeRule Minimum="21" Maximum="130" />
                    <local:AuditRule ValidationStep="ConvertedProposedValue" ValidatesOnTargetUpdated="True" />
                  </Binding.ValidationRules>
                </Binding>
              </TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("BindingView.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Age\")");
        await Assert.That(generated).Contains("Mode = global::System.Windows.Data.BindingMode.TwoWay");
        await Assert.That(generated).Contains("UpdateSourceTrigger = global::System.Windows.Data.UpdateSourceTrigger.Explicit");
        await Assert.That(generated).Contains("NotifyOnValidationError = true");
        await Assert.That(generated).Contains("new global::BindingPropertyFixture.AgeRangeRule()");
        await Assert.That(generated).Contains("new global::BindingPropertyFixture.AuditRule()");
        await Assert.That(generated).Contains(".SetBinding(\"Text\",");
        var firstRule = generated.IndexOf("ValidationRules.Add(rpf2)", StringComparison.Ordinal);
        var secondRule = generated.IndexOf("ValidationRules.Add(rpf3)", StringComparison.Ordinal);
        await Assert.That(firstRule).IsGreaterThan(-1);
        await Assert.That(secondRule).IsGreaterThan(firstRule);
        await Assert.That(emitter.UsesCustomLiteralConverter).IsTrue();
    }

    /// <summary>Supports the framework's explicit validation-rule objects alongside Boolean validation flags.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementEmitsFrameworkRulesAndFlags()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text>
                <Binding Path="Code" ValidatesOnDataErrors="True" ValidatesOnExceptions="True">
                  <Binding.ValidationRules>
                    <DataErrorValidationRule />
                    <ExceptionValidationRule />
                  </Binding.ValidationRules>
                </Binding>
              </TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("FrameworkRules.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("ValidatesOnDataErrors = true");
        await Assert.That(generated).Contains("ValidatesOnExceptions = true");
        await Assert.That(generated).Contains("new global::System.Windows.Controls.DataErrorValidationRule()");
        await Assert.That(generated).Contains("new global::System.Windows.Controls.ExceptionValidationRule()");
    }

    /// <summary>Emits keyed Binding resources with converter lookup and nested custom rules.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ResourceBindingUsesDictionaryLookupAndRules()
    {
        var root = Parse("""
            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:local="clr-namespace:BindingPropertyFixture">
              <Window.Resources>
                <local:IntegerConverter x:Key="IntegerConverter" />
                <Binding x:Key="AgeBinding" Path="Age" Converter="{StaticResource IntegerConverter}">
                  <Binding.ValidationRules>
                    <local:AgeRangeRule Minimum="21" Maximum="130" />
                  </Binding.ValidationRules>
                </Binding>
              </Window.Resources>
            </Window>
            """);
        var emitter = new XamlEmitter(new("BindingResources.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IValueConverter)(rpf0.Resources[\"IntegerConverter\"])");
        await Assert.That(generated).Contains("[\"AgeBinding\"] = rpf2;");
        await Assert.That(generated).Contains("rpf2.ValidationRules.Add(rpf3);");
    }

    /// <summary>Rejects malformed Binding object trees with source-located diagnostics.</summary>
    /// <param name="body">The property-element body.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("<Binding><Button /></Binding>", "supports only the Binding.ValidationRules")]
    [Arguments("<Binding><Binding.ValidationRules>not whitespace</Binding.ValidationRules></Binding>", "cannot contain text")]
    [Arguments("<Binding><Binding.ValidationRules><Button /></Binding.ValidationRules></Binding>", "requires ValidationRule objects")]
    public async Task InvalidBindingTreesReportSourceDiagnostics(string body, string detail)
    {
        var root = Parse($"""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text>{body}</TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("InvalidBinding.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("InvalidBinding.xaml(");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Rejects duplicate assignment of one dependency property.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AttributeAndPropertyElementCannotAssignSameTarget()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Text="literal">
              <TextBox.Text><Binding Path="Value" /></TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("DuplicateBinding.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("cannot be assigned by both");
    }

    /// <summary>Preserves the declared owner when a Binding targets Grid attached properties.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementPreservesGridAttachedPropertyOwner()
    {
        var root = Parse("""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Grid.Row><Binding Path="Row" /></Grid.Row>
              <Grid.ColumnSpan><Binding Path="Span" /></Grid.ColumnSpan>
            </Button>
            """);
        var emitter = new XamlEmitter(new("AttachedBinding.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("SetBinding(global::System.Windows.Controls.Grid.RowProperty");
        await Assert.That(generated).Contains("SetBinding(global::System.Windows.Controls.Grid.ColumnSpanProperty");
    }

    /// <summary>Parses source text while retaining line information for compiler diagnostics.</summary>
    /// <param name="source">The XAML source.</param>
    /// <returns>The root element.</returns>
    private static XamlElement Parse(string source) => XamlDocument.Parse(source);
}
