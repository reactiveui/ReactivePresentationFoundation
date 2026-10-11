// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies tab headers, content and selected-content templates in markup.</summary>
public sealed class TabControlCompilerTests
{
    /// <summary>Compiles visual headers, explicit tabs and content templates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TabsAcceptHeadersContentAndTemplates()
    {
        var element = XamlDocument.Parse("""
            <TabControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TabStripPlacement="Left">
              <TabControl.ContentTemplate><DataTemplate><TextBlock Text="{Binding}" /></DataTemplate></TabControl.ContentTemplate>
              <TabItem IsSelected="True" ContentStringFormat="Value: {0}">
                <TabItem.Header><TextBlock Text="Status" /></TabItem.Header>
                <TabItem.Content><TextBlock Text="Live" /></TabItem.Content>
              </TabItem>
            </TabControl>
            """);
        var emitter = new XamlEmitter(new("Tabs.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("global::System.Windows.Controls.Dock.Left");
        await Assert.That(generated).Contains(".Items.Add(");
        await Assert.That(generated).Contains(".Header =");
        await Assert.That(generated).Contains(".Content =");
        await Assert.That(generated).Contains(".ContentTemplate =");
        await Assert.That(generated).Contains(".ContentStringFormat = \"Value: {0}\"");
    }
}
