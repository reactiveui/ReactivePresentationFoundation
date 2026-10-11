// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies object assignments to DataTrigger.Binding without dependency-property binding APIs.</summary>
public sealed class DataTriggerBindingCompilerTests
{
    /// <summary>Emits a regular binding with lexical resources, rules, and the runtime comparison literal.</summary>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    public async Task CompilesBindingObjectWithResourceConverterAndRules()
    {
        var generated = Compile("""
            <local:ReadyConverter x:Key="ReadyConverter" />
            <Style TargetType="Button"><Style.Triggers>
              <DataTrigger Value="True"><DataTrigger.Binding>
                <Binding Path="Ready" Converter="{StaticResource ReadyConverter}" Mode="OneWay">
                  <Binding.ValidationRules><local:ReadyRule /></Binding.ValidationRules>
                </Binding>
              </DataTrigger.Binding><Setter Property="Content" Value="Ready" /></DataTrigger>
            </Style.Triggers></Style>
            """);

        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Ready\")");
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IValueConverter)(resources[\"ReadyConverter\"])");
        await Assert.That(generated).Contains("Mode = global::System.Windows.Data.BindingMode.OneWay");
        await Assert.That(generated).Contains("new global::DataTriggerBindingFixture.ReadyRule()");
        await Assert.That(generated).Contains(".ValidationRules.Add(");
        await Assert.That(generated).Contains(".Binding = rpf");
        await Assert.That(generated).Contains(".Value = \"True\";");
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
              <ControlTemplate.Triggers><DataTrigger Value="True"><DataTrigger.Binding>
                <MultiBinding Converter="{StaticResource PairConverter}" Mode="OneWay">
                  <Binding Path="First" Converter="{StaticResource ReadyConverter}" />
                  <Binding Path="Second" />
                </MultiBinding>
              </DataTrigger.Binding><DataTrigger.Setters>
                <Setter TargetName="Chrome" Property="Background" Value="Red" />
              </DataTrigger.Setters></DataTrigger></ControlTemplate.Triggers>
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
        await Assert.That(generated).Contains(".Binding = rpf");
        await Assert.That(generated).Contains(".Value = \"True\";");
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
              <DataTrigger Binding="{Binding Ready}" Value="{{value}}" />
            </Style.Triggers></Style>
            """);

        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Ready\")");
        await Assert.That(generated).Contains($".Value = \"{value}\";");
    }

    /// <summary>Rejects duplicate, malformed, and incorrectly namespaced binding object assignments.</summary>
    /// <param name="attributes">The trigger's additional scalar attributes.</param>
    /// <param name="body">The trigger child declarations.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous diagnostic assertions.</returns>
    [Test]
    [Arguments("", "", "requires Binding")]
    [Arguments("Binding=\"{Binding Ready}\"", "<DataTrigger.Binding><Binding /></DataTrigger.Binding>", "can be assigned only once")]
    [Arguments("", "<DataTrigger.Binding><Binding /></DataTrigger.Binding><DataTrigger.Binding><MultiBinding /></DataTrigger.Binding>", "can be assigned only once")]
    [Arguments("", "<DataTrigger.Binding />", "requires exactly one")]
    [Arguments("", "<DataTrigger.Binding><Binding /><Binding /></DataTrigger.Binding>", "requires exactly one")]
    [Arguments("", "<DataTrigger.Binding><Binding /><MultiBinding /></DataTrigger.Binding>", "requires exactly one")]
    [Arguments("", "<DataTrigger.Binding><Button /></DataTrigger.Binding>", "requires a presentation Binding or MultiBinding")]
    [Arguments("", "<wrong:DataTrigger.Binding><Binding /></wrong:DataTrigger.Binding>", "requires the presentation namespace")]
    [Arguments("", "<DataTrigger.Binding><wrong:Binding /></DataTrigger.Binding>", "requires a presentation Binding or MultiBinding")]
    [Arguments("", "<DataTrigger.Binding><wrong:MultiBinding /></DataTrigger.Binding>", "requires a presentation Binding or MultiBinding")]
    [Arguments("", "<DataTrigger.Binding Path=\"Ready\"><Binding /></DataTrigger.Binding>", "cannot contain attributes")]
    [Arguments("", "<DataTrigger.Binding x:Key=\"B\"><Binding /></DataTrigger.Binding>", "cannot contain attributes")]
    [Arguments("", "<DataTrigger.Binding>text<Binding /></DataTrigger.Binding>", "cannot contain text")]
    [Arguments("", "<DataTrigger.Binding><Binding />text</DataTrigger.Binding>", "cannot contain text")]
    [Arguments("", "<DataTrigger.Binding><Binding x:Key=\"B\" /></DataTrigger.Binding>", "Binding object attributes must be unqualified")]
    [Arguments("", "<DataTrigger.Binding><MultiBinding x:Key=\"B\" /></DataTrigger.Binding>", "MultiBinding object attributes must be unqualified")]
    public async Task RejectsInvalidBindingAssignments(string attributes, string body, string detail)
    {
        var failure = await Assert.That(() => Compile($"""
            <Style TargetType="Button"><Style.Triggers>
              <DataTrigger Value="True" {attributes}>{body}</DataTrigger>
            </Style.Triggers></Style>
            """)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.Message).Contains("DataTriggerBinding.xaml(");
        await Assert.That(failure.Message).Contains("error RPF1001:");
        await Assert.That(failure.Message).Contains(detail);
    }

    /// <summary>Compiles trigger resource declarations without invoking the build driver.</summary>
    /// <param name="resources">The resource declarations.</param>
    /// <returns>The generated C# statements.</returns>
    private static string Compile(string resources)
    {
        var root = XamlDocument.Parse($"""
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:local="clr-namespace:DataTriggerBindingFixture"
                                xmlns:wrong="urn:wrong">
              {resources}
            </ResourceDictionary>
            """);
        var emitter = new XamlEmitter(new("DataTriggerBinding.xaml"));
        new ResourceEmitter(new("DataTriggerBinding.xaml"), emitter).EmitDictionary(root, "resources");
        return emitter.Statements.ToString();
    }
}
