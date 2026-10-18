// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks canonical BindingGroup property elements and named member bindings.</summary>
public sealed class BindingGroupCompilerTests
{
    /// <summary>Emits bounded group scalars, ordered rules, and named member bindings.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementEmitsScalarsRulesAndNamedMembers()
    {
        var root = Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:local="clr-namespace:BindingGroupFixture">
              <Grid.BindingGroup>
                <BindingGroup Name="Offer-Terms"
                              NotifyOnValidationError="True"
                              SharesProposedValues="False"
                              ValidatesOnNotifyDataError="True">
                  <BindingGroup.ValidationRules>
                    <local:OfferRule ValidationStep="ConvertedProposedValue" />
                    <local:AuditRule ValidatesOnTargetUpdated="True" />
                  </BindingGroup.ValidationRules>
                </BindingGroup>
              </Grid.BindingGroup>
              <TextBox Text="{Binding Price, Mode=TwoWay, BindingGroupName=Offer-Terms}" />
              <TextBox>
                <TextBox.Text>
                  <Binding Path="Days" Mode="TwoWay" BindingGroupName="Offer-Terms" />
                </TextBox.Text>
              </TextBox>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("BindingGroupView.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Data.BindingGroup()");
        await Assert.That(generated).Contains("Name = \"Offer-Terms\"");
        await Assert.That(generated).Contains("NotifyOnValidationError = true");
        await Assert.That(generated).Contains("SharesProposedValues = false");
        await Assert.That(generated).Contains("ValidatesOnNotifyDataError = true");
        await Assert.That(generated).Contains("BindingGroupName = \"Offer-Terms\"");
        await Assert.That(generated).Contains(".BindingGroup = ");

        var firstRule = generated.IndexOf("ValidationRules.Add(rpf2)", StringComparison.Ordinal);
        var secondRule = generated.IndexOf("ValidationRules.Add(rpf3)", StringComparison.Ordinal);
        var assignment = generated.IndexOf("rpf0.BindingGroup = rpf1", StringComparison.Ordinal);
        await Assert.That(firstRule).IsGreaterThan(-1);
        await Assert.That(secondRule).IsGreaterThan(firstRule);
        await Assert.That(assignment).IsGreaterThan(secondRule);
    }

    /// <summary>Preserves group selector names as strings rather than namescope registrations.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GroupNameDoesNotBecomeATemplateElementName()
    {
        var root = Parse("""
            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Window.Resources>
                <ControlTemplate x:Key="Template" TargetType="Button">
                  <Grid x:Name="SharedName">
                    <Grid.BindingGroup>
                      <BindingGroup Name="SharedName" />
                    </Grid.BindingGroup>
                  </Grid>
                </ControlTemplate>
              </Window.Resources>
            </Window>
            """);
        var emitter = new XamlEmitter(new("BindingGroupTemplate.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Name = \"SharedName\"");
        await Assert.That(generated).Contains(".BindingGroup = ");
    }

    /// <summary>Preserves an explicit FrameworkElement owner even when an application type could hide the CLR member.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitFrameworkElementOwnerUsesACanonicalCast()
    {
        var root = Parse("""
            <local:HiddenGroupGrid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                   xmlns:local="clr-namespace:BindingGroupFixture">
              <FrameworkElement.BindingGroup>
                <BindingGroup Name="Canonical" />
              </FrameworkElement.BindingGroup>
            </local:HiddenGroupGrid>
            """);
        var emitter = new XamlEmitter(new("FrameworkBindingGroupOwner.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("((global::System.Windows.FrameworkElement)rpf0).BindingGroup = rpf1;");
    }

    /// <summary>Reports malformed BindingGroup trees with source locations.</summary>
    /// <param name="group">The malformed group declaration.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("<BindingGroup NotifyOnValidationError=\"perhaps\" />", "requires True or False")]
    [Arguments("<BindingGroup Unknown=\"value\" />", "Unsupported BindingGroup option")]
    [Arguments("<BindingGroup><Button /></BindingGroup>", "supports only the BindingGroup.ValidationRules")]
    [Arguments("<BindingGroup><BindingGroup.ValidationRules><Button /></BindingGroup.ValidationRules></BindingGroup>", "requires ValidationRule objects")]
    [Arguments("<BindingGroup Name=\"{Binding Value}\" />", "Name must be a string literal")]
    public async Task InvalidGroupTreesReportSourceDiagnostics(string group, string detail)
    {
        var root = Parse($"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Grid.BindingGroup>{group}</Grid.BindingGroup>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("InvalidBindingGroup.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("InvalidBindingGroup.xaml(");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Rejects nested markup extensions in a group selector.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BindingGroupNameRequiresAStringLiteral()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     Text="{Binding Value, BindingGroupName={StaticResource GroupName}}" />
            """);
        var emitter = new XamlEmitter(new("InvalidGroupSelector.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("BindingGroupName must be a string literal");
    }

    /// <summary>Parses source text while retaining line information for compiler diagnostics.</summary>
    /// <param name="source">The XAML source.</param>
    /// <returns>The root element.</returns>
    private static XElement Parse(string source) => XElement.Parse(source, LoadOptions.SetLineInfo);
}
