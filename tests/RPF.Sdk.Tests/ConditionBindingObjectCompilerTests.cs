// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies object assignments to Condition.Binding without dependency-property binding APIs.</summary>
public sealed class ConditionBindingObjectCompilerTests
{
    /// <summary>Emits a regular binding with lexical resources, rules, and the runtime comparison literal.</summary>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    public async Task CompilesBindingObjectWithResourceConverterAndRules()
    {
        var generated = Compile("""
            <local:ReadyConverter x:Key="ReadyConverter" />
            <Style TargetType="Button"><Style.Triggers>
              <MultiDataTrigger><MultiDataTrigger.Conditions><Condition Value="True"><Condition.Binding>
                <Binding Path="Ready" Converter="{StaticResource ReadyConverter}" Mode="OneWay">
                  <Binding.ValidationRules><local:ReadyRule /></Binding.ValidationRules>
                </Binding>
              </Condition.Binding></Condition></MultiDataTrigger.Conditions><Setter Property="Content" Value="Ready" /></MultiDataTrigger>
            </Style.Triggers></Style>
            """);

        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Ready\")");
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IValueConverter)(resources[\"ReadyConverter\"])");
        await Assert.That(generated).Contains("Mode = global::System.Windows.Data.BindingMode.OneWay");
        await Assert.That(generated).Contains("new global::ConditionBindingObjectFixture.ReadyRule()");
        await Assert.That(generated).Contains(".ValidationRules.Add(");
        await Assert.That(generated).Contains("Condition { Binding = rpf");
        await Assert.That(generated).Contains("Value = \"True\" }");
        await Assert.That(generated).Contains("global::System.Windows.Controls.Button.ContentProperty, \"Ready\"");
        await Assert.That(generated).Contains(".Triggers.Add(");
        await Assert.That(generated.Contains(".SetBinding(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(generated.Contains(".SetTemplateBinding(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Emits ordered MultiBinding children with dictionary converter lookup in a named template.</summary>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    public async Task CompilesMultiBindingObjectAndPreservesTemplateSetterTarget()
    {
        var generated = Compile("""
            <local:ReadyConverter x:Key="ReadyConverter" />
            <local:PairConverter x:Key="PairConverter" />
            <ControlTemplate x:Key="T" TargetType="Button"><Border x:Name="Chrome" />
              <ControlTemplate.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions><Condition Value="True"><Condition.Binding>
                <MultiBinding Converter="{StaticResource PairConverter}" Mode="OneWay">
                  <Binding Path="First" Converter="{StaticResource ReadyConverter}" />
                  <Binding Path="Second" />
                </MultiBinding>
              </Condition.Binding></Condition></MultiDataTrigger.Conditions><MultiDataTrigger.Setters>
                <Setter TargetName="Chrome" Property="Background" Value="Red" />
              </MultiDataTrigger.Setters></MultiDataTrigger></ControlTemplate.Triggers>
            </ControlTemplate>
            """);

        await Assert.That(generated).Contains("new global::System.Windows.Data.MultiBinding()");
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IMultiValueConverter)(resources[\"PairConverter\"])");
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IValueConverter)(resources[\"ReadyConverter\"])");
        var first = generated.IndexOf("new global::System.Windows.Data.Binding(\"First\")", StringComparison.Ordinal);
        var second = generated.IndexOf("new global::System.Windows.Data.Binding(\"Second\")", StringComparison.Ordinal);
        await Assert.That(first).IsGreaterThan(-1);
        await Assert.That(second).IsGreaterThan(first);
        await Assert.That(generated).Contains(".Bindings.Add(");
        await Assert.That(generated).Contains("Condition { Binding = rpf");
        await Assert.That(generated).Contains("Value = \"True\" }");
        await Assert.That(generated).Contains("global::System.Windows.Controls.Border.BackgroundProperty");
        await Assert.That(generated).Contains("TargetName = \"Chrome\"");
        await Assert.That(generated.Contains(".SetBinding(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(generated.Contains(".SetTemplateBinding(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Preserves scalar strings for runtime conversion with the existing attribute binding form.</summary>
    /// <param name="value">The scalar comparison value.</param>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    [Arguments("True")]
    [Arguments("42")]
    public async Task PreservesAttributeBindingAndScalarValue(string value)
    {
        var generated = Compile($$"""
            <Style TargetType="Button"><Style.Triggers>
              <MultiDataTrigger><MultiDataTrigger.Conditions>
                <Condition Binding="{Binding Ready}" Value="{{value}}" />
              </MultiDataTrigger.Conditions></MultiDataTrigger>
            </Style.Triggers></Style>
            """);

        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Ready\")");
        await Assert.That(generated).Contains($"Value = \"{value}\" }}");
    }

    /// <summary>Rejects duplicate, malformed, and incorrectly namespaced binding object assignments.</summary>
    /// <param name="attributes">The condition's additional scalar attributes.</param>
    /// <param name="body">The condition child declarations.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous diagnostic assertions.</returns>
    [Test]
    [Arguments("", "", "requires Binding")]
    [Arguments("Binding=\"{Binding Ready}\"", "<Condition.Binding><Binding /></Condition.Binding>", "can be assigned only once")]
    [Arguments("", "<Condition.Binding><Binding /></Condition.Binding><Condition.Binding><MultiBinding /></Condition.Binding>", "can be assigned only once")]
    [Arguments("", "<Condition.Binding />", "requires exactly one")]
    [Arguments("", "<Condition.Binding><Binding /><Binding /></Condition.Binding>", "requires exactly one")]
    [Arguments("", "<Condition.Binding><Binding /><MultiBinding /></Condition.Binding>", "requires exactly one")]
    [Arguments("", "<Condition.Binding><Button /></Condition.Binding>", "requires a presentation Binding or MultiBinding")]
    [Arguments("", "<wrong:Condition.Binding><Binding /></wrong:Condition.Binding>", "requires the presentation namespace")]
    [Arguments("", "<Condition.Binding><wrong:Binding /></Condition.Binding>", "requires a presentation Binding or MultiBinding")]
    [Arguments("", "<Condition.Binding><wrong:MultiBinding /></Condition.Binding>", "requires a presentation Binding or MultiBinding")]
    [Arguments("", "<Condition.Binding Path=\"Ready\"><Binding /></Condition.Binding>", "cannot contain attributes")]
    [Arguments("", "<Condition.Binding x:Key=\"B\"><Binding /></Condition.Binding>", "cannot contain attributes")]
    [Arguments("", "<Condition.Binding>text<Binding /></Condition.Binding>", "cannot contain text")]
    [Arguments("", "<Condition.Binding><Binding />text</Condition.Binding>", "cannot contain text")]
    [Arguments("", "<Condition.Binding><Binding x:Key=\"B\" /></Condition.Binding>", "Binding object attributes must be unqualified")]
    [Arguments("", "<Condition.Binding><MultiBinding x:Key=\"B\" /></Condition.Binding>", "MultiBinding object attributes must be unqualified")]
    [Arguments("", "<Condition.Value>True</Condition.Value>", "support only Condition.Binding")]
    [Arguments("", "<Binding />", "support only Condition.Binding")]
    [Arguments("", "text<Condition.Binding><Binding /></Condition.Binding>", "Data conditions cannot contain text")]
    [Arguments("", "<Condition.Binding><Binding /></Condition.Binding>text", "Data conditions cannot contain text")]
    [Arguments("Property=\"IsEnabled\"", "<Condition.Binding><Binding /></Condition.Binding>", "Unsupported resource attribute")]
    [Arguments("SourceName=\"Chrome\"", "<Condition.Binding><Binding /></Condition.Binding>", "SourceName must be empty or omitted")]
    public async Task RejectsInvalidBindingAssignments(string attributes, string body, string detail)
    {
        var failure = await Assert.That(() => Compile($"""
            <Style TargetType="Button"><Style.Triggers>
              <MultiDataTrigger><MultiDataTrigger.Conditions>
                <Condition Value="True" {attributes}>{body}</Condition>
              </MultiDataTrigger.Conditions></MultiDataTrigger>
            </Style.Triggers></Style>
            """)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.Message).Contains("ConditionBindingObject.xaml(");
        await Assert.That(failure.Message).Contains("error RPF1001:");
        await Assert.That(failure.Message).Contains(detail);
    }

    /// <summary>Preserves literal values and omitted or explicit empty data-source metadata.</summary>
    /// <param name="source">The optional empty source attribute.</param>
    /// <param name="value">The scalar comparison value.</param>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    [Arguments("", "True")]
    [Arguments("SourceName=\"\"", "42")]
    public async Task PreservesObjectBindingScalarAndSource(string source, string value)
    {
        var generated = Compile($$"""
            <Style TargetType="Button"><Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>
              <Condition Value="{{value}}" {{source}}><Condition.Binding><Binding Path="Ready" /></Condition.Binding></Condition>
            </MultiDataTrigger.Conditions></MultiDataTrigger></Style.Triggers></Style>
            """);
        await Assert.That(generated).Contains($"Value = \"{value}\"");
        await Assert.That(generated.Contains("SourceName = \"\"", StringComparison.Ordinal)).IsEqualTo(source.Length != 0);
    }

    /// <summary>Rejects object comparison values and absent scalar comparison values.</summary>
    /// <param name="value">The invalid comparison assignment.</param>
    /// <param name="detail">The diagnostic detail.</param>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    [Arguments("", "requires Value")]
    [Arguments("Value=\"{StaticResource Ready}\"", "require a scalar literal")]
    public async Task RejectsInvalidObjectBindingValues(string value, string detail)
    {
        var failure = await Assert.That(() => Compile($$"""
            <Style TargetType="Button"><Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>
              <Condition {{value}}><Condition.Binding><Binding /></Condition.Binding></Condition>
            </MultiDataTrigger.Conditions></MultiDataTrigger></Style.Triggers></Style>
            """)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.Message).Contains(detail);
    }

    /// <summary>Keeps property-trigger conditions scalar even when the child resembles a binding assignment.</summary>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    public async Task RejectsPropertyConditionChildren()
    {
        var failure = await Assert.That(static () => Compile("""
            <Style TargetType="Button"><Style.Triggers><MultiTrigger><MultiTrigger.Conditions>
              <Condition Property="IsEnabled" Value="True"><Condition.Binding><Binding /></Condition.Binding></Condition>
            </MultiTrigger.Conditions></MultiTrigger></Style.Triggers></Style>
            """)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.Message).Contains("Conditions requires scalar Condition declarations.");
    }

    /// <summary>Compiles trigger resource declarations without invoking the build driver.</summary>
    /// <param name="resources">The resource declarations.</param>
    /// <returns>The generated C# statements.</returns>
    private static string Compile(string resources)
    {
        var root = XamlDocument.Parse($"""
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:local="clr-namespace:ConditionBindingObjectFixture"
                                xmlns:wrong="urn:wrong">
              {resources}
            </ResourceDictionary>
            """);
        var emitter = new XamlEmitter(new("ConditionBindingObject.xaml"));
        new ResourceEmitter(new("ConditionBindingObject.xaml"), emitter).EmitDictionary(root, "resources");
        return emitter.Statements.ToString();
    }
}
