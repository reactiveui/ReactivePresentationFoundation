// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes generated items-control text content against the actual runtime.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>Text normalization and element order match the WPF 10.0.13 oracle.</summary>
    /// <param name="content">The implicit source content.</param>
    /// <param name="first">The first expected string.</param>
    /// <param name="last">The last expected string.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(" before <Button/> after ", "before ", " after")]
    [Arguments(" before <local:DerivedTrimItem/> after ", "before", "after")]
    public async Task GeneratedItemsPreserveOrderAndNeighborTrimming(string content, string first, string last)
    {
        var markup = $"<ItemsControl x:Name=\"Host\">{content}</ItemsControl>";
        var verify = $$"""
            var view = new View(); view.InitializeComponent();
            return view.Host.Items.Count == 3 && Equals(view.Host.Items[0], {{XamlSyntax.Quote(first)}})
                && view.Host.Items[1] is global::System.Windows.FrameworkElement && Equals(view.Host.Items[2], {{XamlSyntax.Quote(last)}});
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Preserved text ignores a neighboring type's trim attribute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedItemsHonorPreservedWhitespace()
    {
        const string markup = "<ItemsControl x:Name=\"Host\" xml:space=\"preserve\"> before <local:TrimItem/> after </ItemsControl>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Host.Items.Count == 3 && Equals(view.Host.Items[0], " before ") && Equals(view.Host.Items[2], " after ");
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Adjacent text and CDATA form one item with WPF whitespace normalization.</summary>
    /// <param name="owner">The control that owns the implicit text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ItemsControl")]
    [Arguments("ListBox")]
    public async Task GeneratedItemsCoalesceAdjacentText(string owner)
    {
        var markup = $"<{owner} x:Name=\"Host\">a<![CDATA[  x  ]]>b</{owner}>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Host.Items.Count == 1 && Equals(view.Host.Items[0], "a x b");
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Explicit Items content supports text and string objects in their source order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedExplicitItemsIncludeStringObjects()
    {
        const string markup = "<ItemsControl x:Name=\"Host\"><ItemsControl.Items>before<x:String>  hi   there  </x:String>after</ItemsControl.Items></ItemsControl>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Host.Items.Count == 3 && Equals(view.Host.Items[0], "before") && Equals(view.Host.Items[1], "hi there")
                && Equals(view.Host.Items[2], "after");
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Preserved whitespace flows from an ancestor into the Items property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedExplicitItemsInheritXmlSpace()
    {
        const string markup = "<Grid xml:space=\"preserve\"><ItemsControl x:Name=\"Host\"><ItemsControl.Items>  before  <Button/>  after  </ItemsControl.Items></ItemsControl></Grid>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Host.Items.Count == 3 && Equals(view.Host.Items[0], "  before  ") && Equals(view.Host.Items[2], "  after  ");
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>An explicit default scope overrides inherited whitespace preservation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedItemsResetXmlSpace()
    {
        const string markup = "<Grid xml:space=\"preserve\"><ItemsControl x:Name=\"Host\" xml:space=\"default\">  before  <Button/>  after  </ItemsControl></Grid>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Host.Items.Count == 3 && Equals(view.Host.Items[0], "before ") && Equals(view.Host.Items[2], " after");
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Template-created item content uses the same ordered text path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedTemplateItemsKeepTextOrder()
    {
        const string markup = """
            <Button x:Name="Target"><Button.Template><ControlTemplate TargetType="Button">
              <ItemsControl x:Name="Host"> before <Button/> after </ItemsControl>
            </ControlTemplate></Button.Template></Button>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var template = view.Target.Template;
            if (template is null || !view.Target.ApplyTemplate()) return false;
            var host = template.FindName("Host", view.Target) as global::System.Windows.Controls.ItemsControl;
            return host is not null && host.Items.Count == 3 && Equals(host.Items[0], "before ")
                && host.Items[1] is global::System.Windows.Controls.Button && Equals(host.Items[2], " after");
            """;
        await ExecuteAsync(markup, verify);
    }
}
