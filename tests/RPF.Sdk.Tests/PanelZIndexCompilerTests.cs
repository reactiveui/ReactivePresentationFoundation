// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies attached panel drawing indices in WPF XAML.</summary>
public sealed class PanelZIndexCompilerTests
{
    /// <summary>Positive and negative indices emit attached-property accessors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SignedIndicesEmitAttachedAccessors()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Panel.ZIndex="1"/><Border Panel.ZIndex="-2147483648"/>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("ZIndex.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("global::System.Windows.Controls.Panel.SetZIndex(");
        await Assert.That(generated).Contains(", 1);");
        await Assert.That(generated).Contains(", -2147483648);");
    }

    /// <summary>Bindings and live resources target the attached dependency property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingAndResourcePreserveAttachedOwner()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Panel.ZIndex="{Binding Layer}"/>
              <Border Panel.ZIndex="{DynamicResource Layer}"/>
              <Border Panel.ZIndex="{StaticResource Layer}"/>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("ZIndexResources.xaml"));
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("SetBinding(global::System.Windows.Controls.Panel.ZIndexProperty,");
        await Assert.That(emitter.Statements.ToString()).Contains("SetResourceReference(global::System.Windows.Controls.Panel.ZIndexProperty,");
        await Assert.That(emitter.DeferredStatements.ToString()).Contains("SetValue(global::System.Windows.Controls.Panel.ZIndexProperty, (int)");
    }

    /// <summary>Template indices retain template value and binding precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateIndicesUseTemplateStorage()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Panel.ZIndex="-1"/>
              <Border Panel.ZIndex="{Binding Layer}"/>
              <Border Panel.ZIndex="{TemplateBinding Layer}"/>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("ZIndexTemplate.xaml"));
        _ = emitter.Emit(element, null, true);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("SetTemplateValue(global::System.Windows.Controls.Panel.ZIndexProperty, -1);");
        await Assert.That(generated).Contains("SetTemplateBinding(global::System.Windows.Controls.Panel.ZIndexProperty,");
    }
}
