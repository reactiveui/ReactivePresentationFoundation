// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks lexical isolation of nested compiled template factories.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>Nested generated factories compile and retain their own template owner.</summary>
    /// <returns>The actual generated-consumer ownership assertions.</returns>
    [Test]
    public async Task NestedCompiledTemplateFactoriesKeepIndependentOwnersAsync()
    {
        const string markup = """
            <UserControl Name="root">
              <Control x:Name="Host" Width="100">
                <Control.Template>
                  <ControlTemplate TargetType="Control">
                    <Control Width="23">
                      <Control.Template>
                        <ControlTemplate TargetType="Control">
                          <Border Width="{TemplateBinding Width}" />
                        </ControlTemplate>
                      </Control.Template>
                    </Control>
                  </ControlTemplate>
                </Control.Template>
              </Control>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (!view.Host.ApplyTemplate()) return false;
            var inner = (global::System.Windows.Controls.Control)
                global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            if (!inner.ApplyTemplate()) return false;
            var leaf = (global::System.Windows.Controls.Border)
                global::System.Windows.Media.VisualTreeHelper.GetChild(inner, 0);
            return ReferenceEquals(inner.TemplatedParent, view.Host) &&
                ReferenceEquals(leaf.TemplatedParent, inner) && leaf.Width == 23;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }
}
