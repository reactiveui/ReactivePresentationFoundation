// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes independently named multi-condition sources through genuine generated consumers.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>The independent consumer checks for conjunction, value restoration, metadata, and retirement.</summary>
    private const string NamedConditionVerification = """
        var view = new View();
        view.InitializeComponent();
        if (!view.Templated.ApplyTemplate() || view.Templated.Template is null) return false;
        var template = view.Templated.Template;
        var track = template.FindName("Track", view.Templated) as global::System.Windows.Controls.ProgressBar;
        var gate = template.FindName("Gate", view.Templated) as global::System.Windows.Controls.Border;
        var chrome = template.FindName("Chrome", view.Templated) as global::System.Windows.Controls.Border;
        var trigger = template.Triggers[0] as global::System.Windows.MultiTrigger;
        if (track is null || gate is null || chrome is null || trigger is null || chrome.Opacity != 1) return false;
        if (trigger.Conditions.Count != 3 || trigger.Conditions[0].SourceName != "Track" ||
            trigger.Conditions[1].SourceName != "Gate" || trigger.Conditions[2].SourceName is not null) return false;
        track.IsIndeterminate = true;
        if (chrome.Opacity != 1) return false;
        gate.Width = 10;
        if (chrome.Opacity != 0.25) return false;
        track.IsIndeterminate = false;
        if (chrome.Opacity != 1) return false;
        track.IsIndeterminate = true;
        if (chrome.Opacity != 0.25) return false;
        gate.Width = 20;
        if (chrome.Opacity != 1) return false;
        gate.Width = 10;
        if (chrome.Opacity != 0.25) return false;
        view.Templated.IsEnabled = false;
        if (chrome.Opacity != 1) return false;
        view.Templated.IsEnabled = true;
        if (chrome.Opacity != 0.25) return false;
        view.Templated.Template = null;
        if (chrome.Opacity != 1) return false;
        track.IsIndeterminate = false;
        track.IsIndeterminate = true;
        gate.Width = 20;
        gate.Width = 10;
        view.Templated.IsEnabled = false;
        view.Templated.IsEnabled = true;
        return chrome.Opacity == 1 && !view.Templated.IsLoaded;
        """;

    /// <summary>Toggles each child and self independently, restores inactive values, and retires observers.</summary>
    /// <param name="nameAttribute">The equivalent template name declaration.</param>
    /// <returns>The asynchronous generated consumer assertions.</returns>
    [Test]
    [Arguments("x:Name")]
    [Arguments("Name")]
    public async Task NamedConditionsExecuteIndependentGeneratedChanges(string nameAttribute)
    {
        var markup = $$"""
            <UserControl Width="100"><Button x:Name="Templated" IsEnabled="True">
              <Button.Template><ControlTemplate TargetType="Button"><StackPanel>
                <ProgressBar {{nameAttribute}}="Track" IsIndeterminate="False" />
                <Border {{nameAttribute}}="Gate" Width="20" />
                <Border {{nameAttribute}}="Chrome" Opacity="1" />
              </StackPanel><ControlTemplate.Triggers><MultiTrigger><MultiTrigger.Conditions>
                <Condition SourceName="Track" Property="IsIndeterminate" Value="True" />
                <Condition SourceName="Gate" Property="Width" Value="10" />
                <Condition Property="IsEnabled" Value="True" />
              </MultiTrigger.Conditions><Setter TargetName="Chrome" Property="Opacity" Value="0.25" />
              </MultiTrigger></ControlTemplate.Triggers></ControlTemplate></Button.Template>
            </Button></UserControl>
            """;
        await Assert.That(await ExecuteAsync(markup, NamedConditionVerification)).IsEqualTo(0);
    }
}
