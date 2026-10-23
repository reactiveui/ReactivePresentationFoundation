// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies header control literals, property elements, and event bindings.</summary>
public sealed class HeaderedControlCompilerTests
{
    /// <summary>Compiles header/content trees and exact event member names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderPropertyElementsAndExpansionEventsCompile()
    {
        var element = XamlDocument.Parse("""
            <GroupBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Header="Options">
              <Expander IsExpanded="True" ExpandDirection="Right" Expanded="OnExpanded" Collapsed="OnCollapsed">
                <Expander.Header><TextBlock Text="Choices" /></Expander.Header>
                <Expander.HeaderTemplate><DataTemplate><TextBlock Text="{Binding}" /></DataTemplate></Expander.HeaderTemplate>
                <RadioButton GroupName="Options" Content="Choice" IsChecked="True" Visibility="Visible" />
              </Expander>
            </GroupBox>
            """);
        var emitter = new XamlEmitter(new("Options.xaml"));
        _ = emitter.Emit(element, null, false);
        var statements = emitter.Statements.ToString();
        await Assert.That(statements).Contains("new global::System.Windows.Controls.GroupBox()");
        await Assert.That(statements).Contains("new global::System.Windows.Controls.Expander()");
        await Assert.That(statements).Contains("new global::System.Windows.Controls.RadioButton()");
        await Assert.That(statements).Contains(".Header =");
        await Assert.That(statements).Contains(".HeaderTemplate =");
        await Assert.That(statements).Contains(".Expanded +=");
        await Assert.That(statements).Contains(".Collapsed +=");
        await Assert.That(statements).Contains("global::System.Windows.Controls.ExpandDirection.Right");
        await Assert.That(statements).Contains("global::System.Windows.Visibility.Visible");
    }
}
