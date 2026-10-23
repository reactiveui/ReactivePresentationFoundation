// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies item and content selector markup compilation.</summary>
public sealed class DataTemplateSelectorCompilerTests
{
    /// <summary>The portable presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The split segment count produced by two selector constructions.</summary>
    private const int SelectorConstructionSegments = 3;

    /// <summary>Selector attributes compile as dependency-property resource assignments with the correct owner types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorResourceAttributesUsePortableDependencyProperties()
    {
        var element = XamlDocument.Parse($$"""
            <StackPanel xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <StackPanel.Resources><DataTemplateSelector x:Key="Selector" /></StackPanel.Resources>
              <ListBox ItemTemplateSelector="{StaticResource Selector}" />
              <ContentControl ContentTemplateSelector="{DynamicResource Selector}" />
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new("Selectors.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.Statements.ToString() + emitter.DeferredStatements;

        await Assert.That(source).Contains(".ItemTemplateSelector = (global::System.Windows.Controls.DataTemplateSelector)");
        await Assert.That(source).Contains("SetResourceReference(global::System.Windows.Controls.ContentControl.ContentTemplateSelectorProperty");
    }

    /// <summary>Selector property elements create selector objects for items and standalone content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorPropertyElementsCreateAssignableResources()
    {
        var element = XamlDocument.Parse($$"""
            <StackPanel xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <ListBox><ListBox.ItemTemplateSelector><DataTemplateSelector /></ListBox.ItemTemplateSelector></ListBox>
              <ContentControl><ContentControl.ContentTemplateSelector><DataTemplateSelector /></ContentControl.ContentTemplateSelector></ContentControl>
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new("SelectorElements.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.Statements.ToString();

        await Assert.That(source.Split("new global::System.Windows.Controls.DataTemplateSelector()").Length).IsEqualTo(SelectorConstructionSegments);
        await Assert.That(source).Contains(".ItemTemplateSelector =");
        await Assert.That(source).Contains(".ContentTemplateSelector =");
    }

    /// <summary>An ItemsPresenter can project an owning HeaderedItemsControl's generated containers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderedItemsTemplateCreatesItemsPresenter()
    {
        var element = XamlDocument.Parse($$"""
            <HeaderedItemsControl xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <HeaderedItemsControl.Template>
                <ControlTemplate TargetType="HeaderedItemsControl">
                  <StackPanel>
                    <ContentPresenter Content="{TemplateBinding Header}" />
                    <ItemsPresenter />
                  </StackPanel>
                </ControlTemplate>
              </HeaderedItemsControl.Template>
            </HeaderedItemsControl>
            """);
        var emitter = new XamlEmitter(new("ItemsPresenter.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.Statements.ToString();

        await Assert.That(source).Contains("new global::System.Windows.Controls.ItemsPresenter()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.ControlTemplate {");
    }
}
