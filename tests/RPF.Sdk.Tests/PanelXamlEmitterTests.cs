// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies panel construction and attached layout properties.</summary>
public sealed class PanelXamlEmitterTests
{
    /// <summary>Emits clipping literals, bindings and template storage without source changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClippingEmitsLiteralsBindingsAndTemplateValues()
    {
        var root = XElement.Parse("""
            <Canvas xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" ClipToBounds="True">
              <Border ClipToBounds="{Binding IsClipped}" />
            </Canvas>
            """);
        var emitter = new XamlEmitter(new("Clipping.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("rpf0.ClipToBounds = true;");
        await Assert.That(generated).Contains("SetBinding(\"ClipToBounds\",");

        var template = new XamlEmitter(new("ClippingTemplate.xaml"));
        var templateRoot = XElement.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" ClipToBounds="False" />
            """);
        _ = template.Emit(templateRoot, null, true);
        await Assert.That(template.Statements.ToString()).Contains("SetTemplateValue(global::System.Windows.Controls.Border.ClipToBoundsProperty, false)");
    }

    /// <summary>Emits Canvas children with all four numeric attached offsets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanvasEmitsChildrenAndAttachedOffsets()
    {
        var root = XElement.Parse("""
            <Canvas xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Canvas.Left="-10" Canvas.Top="5.5" Canvas.Right="20" Canvas.Bottom="NaN" />
            </Canvas>
            """);
        var emitter = new XamlEmitter(new("Canvas.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Controls.Canvas()");
        await Assert.That(generated).Contains("rpf0.Children.Add(rpf1);");
        await Assert.That(generated).Contains("Canvas.SetLeft(rpf1, -10d)");
        await Assert.That(generated).Contains("Canvas.SetTop(rpf1, 5.5d)");
        await Assert.That(generated).Contains("Canvas.SetRight(rpf1, 20d)");
        await Assert.That(generated).Contains("Canvas.SetBottom(rpf1, global::System.Double.NaN)");
    }

    /// <summary>Emits DockPanel children, docking direction and final-child filling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DockPanelEmitsChildrenDockAndLastChildFill()
    {
        var root = XElement.Parse("""
            <DockPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" LastChildFill="False">
              <Border DockPanel.Dock="Right" />
            </DockPanel>
            """);
        var emitter = new XamlEmitter(new("DockPanel.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Controls.DockPanel()");
        await Assert.That(generated).Contains("rpf0.Children.Add(rpf1);");
        await Assert.That(generated).Contains("rpf0.LastChildFill = false;");
        await Assert.That(generated).Contains("DockPanel.SetDock(rpf1, global::System.Windows.Controls.Dock.Right)");
    }

    /// <summary>Preserves attached-property ownership when emitting a binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanvasBindingUsesAttachedDependencyProperty()
    {
        var root = XElement.Parse("""
            <Canvas xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Canvas.Left="{Binding Offset}" />
            </Canvas>
            """);
        var emitter = new XamlEmitter(new("CanvasBinding.xaml"));
        _ = emitter.Emit(root, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("SetBinding(global::System.Windows.Controls.Canvas.LeftProperty,");
    }

    /// <summary>Emits an element-name source for an attached Canvas offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanvasBindingEmitsElementNameSource()
    {
        var root = XElement.Parse("""
            <Canvas xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Canvas.Left="{Binding Width, ElementName = DockLeft }" />
            </Canvas>
            """);
        var emitter = new XamlEmitter(new("CanvasElementName.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("SetBinding(global::System.Windows.Controls.Canvas.LeftProperty,");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Width\") { ElementName = \"DockLeft\" }");
    }

    /// <summary>Rejects malformed element names and conflicting binding sources.</summary>
    /// <param name="markup">The invalid binding expression.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("{Binding Width, ElementName= }")]
    [Arguments("{Binding Width, ElementName=Dock Left}")]
    [Arguments("{Binding Width, ElementName=DockLeft, RelativeSource={RelativeSource TemplatedParent}}")]
    [Arguments("{Binding Width, ElementName=DockLeft, Source=Other}")]
    public async Task CanvasBindingRejectsInvalidElementNameSource(string markup)
    {
        var root = new XElement(
            XName.Get("Canvas", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"),
            new XElement(
                XName.Get("Border", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"),
                new XAttribute("Canvas.Left", markup)));
        var emitter = new XamlEmitter(new("InvalidCanvasElementName.xaml"));
        await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Preserves attached-property ownership for template bindings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanvasTemplateBindingUsesAttachedDependencyProperty()
    {
        var root = XElement.Parse("""
            <Canvas xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border Canvas.Top="{Binding Offset}" />
            </Canvas>
            """);
        var emitter = new XamlEmitter(new("CanvasTemplateBinding.xaml"));
        _ = emitter.Emit(root, null, true);
        await Assert.That(emitter.Statements.ToString()).Contains("SetTemplateBinding(global::System.Windows.Controls.Canvas.TopProperty,");
    }

    /// <summary>Preserves template precedence for attached layout values and panel filling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PanelTemplateLiteralsUseTemplateValues()
    {
        var root = XElement.Parse("""
            <DockPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" LastChildFill="True">
              <Border DockPanel.Dock="Bottom" Canvas.Top="3" />
            </DockPanel>
            """);
        var emitter = new XamlEmitter(new("PanelTemplate.xaml"));
        _ = emitter.Emit(root, null, true);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("SetTemplateValue(global::System.Windows.Controls.DockPanel.LastChildFillProperty, true)");
        await Assert.That(generated).Contains("SetTemplateValue(global::System.Windows.Controls.DockPanel.DockProperty, global::System.Windows.Controls.Dock.Bottom)");
        await Assert.That(generated).Contains("SetTemplateValue(global::System.Windows.Controls.Canvas.TopProperty, 3d)");
    }
}
