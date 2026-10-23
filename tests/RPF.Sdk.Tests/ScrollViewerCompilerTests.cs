// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies scrolling markup in unchanged WPF views.</summary>
public sealed class ScrollViewerCompilerTests
{
    /// <summary>Compiles a scrolling content host and its axis policies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentAndVisibilityPoliciesCompile()
    {
        var element = XamlDocument.Parse("""
            <ScrollViewer xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          HorizontalScrollBarVisibility="Auto" VerticalScrollBarVisibility="Hidden" CanContentScroll="False">
              <TextBlock Text="Scrollable content"/>
            </ScrollViewer>
            """);
        var emitter = new XamlEmitter(new("Scrolling.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("global::System.Windows.Controls.ScrollViewer");
        await Assert.That(generated).Contains(".Content =");
        await Assert.That(generated).Contains("global::System.Windows.Controls.ScrollBarVisibility.Auto");
        await Assert.That(generated).Contains("global::System.Windows.Controls.ScrollBarVisibility.Hidden");
        await Assert.That(generated).Contains(".CanContentScroll = false;");
    }

    /// <summary>Compiles attached scrolling policies on content controls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedVisibilityPoliciesCompile()
    {
        var element = XamlDocument.Parse("""
            <ContentControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                            ScrollViewer.HorizontalScrollBarVisibility="Disabled"
                            ScrollViewer.VerticalScrollBarVisibility="Visible" ScrollViewer.CanContentScroll="False"/>
            """);
        var emitter = new XamlEmitter(new("AttachedScrolling.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("ScrollViewer.SetHorizontalScrollBarVisibility(");
        await Assert.That(generated).Contains("ScrollViewer.SetVerticalScrollBarVisibility(");
        await Assert.That(generated).Contains("global::System.Windows.Controls.ScrollBarVisibility.Disabled");
        await Assert.That(generated).Contains("global::System.Windows.Controls.ScrollBarVisibility.Visible");
        await Assert.That(generated).Contains("ScrollViewer.SetCanContentScroll(");
    }

    /// <summary>Preserves template precedence for ordinary and attached scrolling policies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateVisibilityPoliciesUseTemplateStorage()
    {
        var element = XamlDocument.Parse("""
            <ScrollViewer xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          HorizontalScrollBarVisibility="Auto" ScrollViewer.VerticalScrollBarVisibility="Visible" MinHeight="20" MaxHeight="50"/>
            """);
        var emitter = new XamlEmitter(new("ScrollingTemplate.xaml"));
        _ = emitter.Emit(element, null, true);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(".SetTemplateValue(global::System.Windows.Controls.ScrollViewer.HorizontalScrollBarVisibilityProperty,");
        await Assert.That(generated).Contains(".SetTemplateValue(global::System.Windows.Controls.ScrollViewer.VerticalScrollBarVisibilityProperty,");
        await Assert.That(generated).Contains(".SetTemplateValue(global::System.Windows.Controls.ScrollViewer.MinHeightProperty,");
        await Assert.That(generated).Contains(".SetTemplateValue(global::System.Windows.Controls.ScrollViewer.MaxHeightProperty,");
    }

    /// <summary>Compiles an unbounded maximum dimension using the native XAML spelling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InfiniteMaximumDimensionsCompile()
    {
        var element = XamlDocument.Parse("""
            <ScrollViewer xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" MaxWidth="Infinity" MaxHeight="Infinity"/>
            """);
        var emitter = new XamlEmitter(new("UnboundedScrolling.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(".MaxWidth = global::System.Double.PositiveInfinity;");
        await Assert.That(generated).Contains(".MaxHeight = global::System.Double.PositiveInfinity;");
    }
}
