// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes named trigger sources through the existing generated consumer harness.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Toggles a named child independently of its control and restores the template value.</summary>
    /// <param name="sourceNameAttribute">The equivalent template name declaration.</param>
    /// <returns>The asynchronous actual generated consumer assertions.</returns>
    [Test]
    [Arguments("x:Name")]
    [Arguments("Name")]
    public async Task NamedTriggerSourceExecutesGeneratedChildChanges(string sourceNameAttribute)
    {
        var markup = $$"""
            <UserControl Width="100">
              <Button x:Name="Templated" IsEnabled="True">
                <Button.Template><ControlTemplate TargetType="Button">
                  <StackPanel>
                    <ProgressBar {{sourceNameAttribute}}="Track" IsIndeterminate="False" />
                    <Border x:Name="Chrome" Opacity="1" />
                  </StackPanel>
                  <ControlTemplate.Triggers>
                    <Trigger SourceName="Track" Property="IsIndeterminate" Value="True">
                      <Setter TargetName="Chrome" Property="Opacity" Value="0.25" />
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate></Button.Template>
              </Button>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            if (!view.Templated.ApplyTemplate() || view.Templated.Template is null) return false;
            var track = view.Templated.Template.FindName("Track", view.Templated) as global::System.Windows.Controls.ProgressBar;
            var chrome = view.Templated.Template.FindName("Chrome", view.Templated) as global::System.Windows.Controls.Border;
            if (track is null || chrome is null || chrome.Opacity != 1) return false;
            track.IsIndeterminate = true;
            if (chrome.Opacity != 0.25 || !view.Templated.IsEnabled) return false;
            track.IsIndeterminate = false;
            if (chrome.Opacity != 1) return false;
            track.IsIndeterminate = true;
            return chrome.Opacity == 0.25 && !view.Templated.IsLoaded;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
