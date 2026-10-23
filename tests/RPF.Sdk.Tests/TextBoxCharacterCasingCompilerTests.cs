// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks typed CharacterCasing assignments from unchanged WPF XAML.</summary>
public sealed class TextBoxCharacterCasingCompilerTests
{
    /// <summary>The source page used by these compiler checks.</summary>
    private const string SourcePage = "Casing.xaml";

    /// <summary>Compiles each supported casing to the public WPF enum.</summary>
    /// <param name="casing">The XAML enum literal.</param>
    /// <param name="expected">The independently expected canonical enum name.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("Normal", "Normal")]
    [Arguments("Lower", "Lower")]
    [Arguments("Upper", "Upper")]
    [Arguments("lower", "Lower")]
    [Arguments("  Upper  ", "Upper")]
    [Arguments("0", "Normal")]
    [Arguments("1", "Lower")]
    [Arguments("2", "Upper")]
    [Arguments("+1", "Lower")]
    [Arguments("-0", "Normal")]
    [Arguments("01", "Lower")]
    [Arguments("Normal, Lower", "Lower")]
    [Arguments("Lower, Lower", "Lower")]
    [Arguments("Normal, Upper", "Upper")]
    [Arguments("0, 1", "Lower")]
    [Arguments("0, 2", "Upper")]
    public async Task LiteralEmitsTypedAssignment(string casing, string expected)
    {
        var element = XamlDocument.Parse($"""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" CharacterCasing="{casing}" Text="Mixed" />
            """);
        var emitter = new XamlEmitter(new(SourcePage));
        _ = emitter.Emit(element, null, false);
        var statements = emitter.Statements.ToString();
        await Assert.That(statements).Contains($".CharacterCasing = global::System.Windows.Controls.CharacterCasing.{expected};");
        await Assert.That(statements).Contains(".Text = \"Mixed\";");
    }

    /// <summary>Rejects undefined casing with a source diagnostic.</summary>
    /// <param name="casing">The invalid or unsupported scalar literal.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("Undefined")]
    [Arguments("3")]
    [Arguments("-1")]
    [Arguments("2147483648")]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("Lower, Upper")]
    [Arguments("1, 2")]
    public async Task UndefinedLiteralProducesDiagnostic(string casing)
    {
        var element = XamlDocument.Parse($"""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" CharacterCasing="{casing}" />
            """);
        var emitter = new XamlEmitter(new(SourcePage));
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Checks resources, bindings, setters and template values keep typed dependency-property semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceBindingStyleAndTemplateAssignmentsUseTypedProperty()
    {
        var element = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <UserControl.Resources>
                <Style x:Key="CasingStyle" TargetType="TextBox"><Setter Property="CharacterCasing" Value="upper" /></Style>
              </UserControl.Resources>
              <StackPanel>
                <TextBox CharacterCasing="{StaticResource InputCasing}" />
                <TextBox CharacterCasing="{DynamicResource InputCasing}" />
                <TextBox CharacterCasing="{Binding CharacterCasing}" />
                <TextBox Style="{StaticResource CasingStyle}" />
                <TextBox CharacterCasing="Upper">
                  <TextBox.Template><ControlTemplate TargetType="TextBox">
                    <StackPanel>
                      <TextBox CharacterCasing="  lOwEr  " />
                      <TextBox CharacterCasing="{TemplateBinding CharacterCasing}" />
                    </StackPanel>
                  </ControlTemplate></TextBox.Template>
                </TextBox>
              </StackPanel>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new(SourcePage));
        _ = emitter.Emit(element, null, false);
        var statements = emitter.Statements.ToString() + emitter.DeferredStatements;
        await Assert.That(statements).Contains("(global::System.Windows.Controls.CharacterCasing)");
        await Assert.That(statements).Contains(".SetResourceReference(global::System.Windows.Controls.TextBox.CharacterCasingProperty, \"InputCasing\")");
        await Assert.That(statements).Contains(".SetBinding(\"CharacterCasing\"");
        await Assert.That(statements).Contains(
            "new global::System.Windows.Setter(global::System.Windows.Controls.TextBox.CharacterCasingProperty, global::System.Windows.Controls.CharacterCasing.Upper)");
        await Assert.That(statements).Contains(".SetTemplateValue(global::System.Windows.Controls.TextBox.CharacterCasingProperty, global::System.Windows.Controls.CharacterCasing.Lower)");
        await Assert.That(statements).Contains(".SetTemplateBinding(\"CharacterCasing\"");
    }
}
