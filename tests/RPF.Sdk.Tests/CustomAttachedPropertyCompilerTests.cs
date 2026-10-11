// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks application-defined attached-property attribute compilation.</summary>
public sealed class CustomAttachedPropertyCompilerTests
{
    /// <summary>A CLR-namespaced attached literal uses its declared accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiteralUsesCustomAttachedAccessors()
    {
        var root = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:local="clr-namespace:Parity.Controls"
                  local:ScopeOwner.Label="workspace" />
            """);
        var emitter = new XamlEmitter(new("CustomAttached.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("global::Parity.Controls.ScopeOwner.GetLabel(");
        await Assert.That(generated).Contains("global::Parity.Controls.ScopeOwner.SetLabel(");
        await Assert.That(generated).Contains("\"workspace\"");
        await Assert.That(emitter.UsesCustomLiteralConverter).IsTrue();
    }

    /// <summary>Template literals retain the attached dependency property's template-value precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateLiteralUsesAttachedDependencyPropertyIdentity()
    {
        var root = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:local="clr-namespace:Parity.Controls"
                    local:ScopeOwner.Label="template" />
            """);
        var emitter = new XamlEmitter(new("CustomAttachedTemplate.xaml"));

        _ = emitter.Emit(root, null, true);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("SetTemplateValue(global::Parity.Controls.ScopeOwner.LabelProperty,");
        await Assert.That(generated).Contains("global::Parity.Controls.ScopeOwner.GetLabel(");
    }

    /// <summary>Bindings and resources preserve the application-defined attached owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupUsesCustomAttachedDependencyPropertyIdentity()
    {
        var root = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:local="clr-namespace:Parity.Controls">
              <Border local:ScopeOwner.Label="{Binding Scope}" />
              <Border local:ScopeOwner.Label="{DynamicResource LiveScope}" />
              <Border local:ScopeOwner.Label="{StaticResource FixedScope}" />
            </Grid>
            """);
        var emitter = new XamlEmitter(new("CustomAttachedMarkup.xaml"));

        _ = emitter.Emit(root, null, false);

        const string Target = "global::Parity.Controls.ScopeOwner.LabelProperty";
        await Assert.That(emitter.Statements.ToString()).Contains($"SetBinding({Target},");
        await Assert.That(emitter.Statements.ToString()).Contains($"SetResourceReference({Target},");
        await Assert.That(emitter.DeferredStatements.ToString()).Contains($"SetValue({Target},");
    }

    /// <summary>Template markup preserves the custom owner and the template value layer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateMarkupUsesCustomAttachedDependencyPropertyIdentity()
    {
        var root = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:local="clr-namespace:Parity.Controls">
              <Border local:ScopeOwner.Label="{Binding Scope}" />
              <Border local:ScopeOwner.Label="{TemplateBinding Scope}" />
              <Border local:ScopeOwner.Label="{DynamicResource LiveScope}" />
              <Border local:ScopeOwner.Label="{StaticResource FixedScope}" />
            </Grid>
            """);
        var emitter = new XamlEmitter(new("CustomAttachedTemplateMarkup.xaml")) { ResourceLookup = "resources" };

        _ = emitter.Emit(root, null, true);

        const string Target = "global::Parity.Controls.ScopeOwner.LabelProperty";
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains($"SetTemplateBinding({Target},");
        await Assert.That(generated).Contains($"SetTemplateResourceReference({Target},");
        await Assert.That(generated).Contains($"SetTemplateValue({Target}, resources[\"FixedScope\"]);");
    }

    /// <summary>An x:Static value uses the attached setter on ordinary content.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task StaticMemberUsesCustomAttachedSetter()
    {
        var root = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:local="clr-namespace:Parity.Controls"
                    local:ScopeOwner.Label="{x:Static local:ScopeValues.Default}" />
            """);
        var emitter = new XamlEmitter(new("CustomAttachedStatic.xaml"));

        _ = emitter.Emit(root, null, false);

        await Assert.That(emitter.Statements.ToString()).Contains(
            "global::Parity.Controls.ScopeOwner.SetLabel(rpf0, global::Parity.Controls.ScopeValues.Default);");
    }
}
