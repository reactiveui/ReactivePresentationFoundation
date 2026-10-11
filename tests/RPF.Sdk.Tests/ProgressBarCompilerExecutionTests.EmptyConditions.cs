// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes generated setter conjunctions with no conditions.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Compiles empty multi-trigger conditions and executes their unconditional opacity setters.</summary>
    /// <param name="kind">The multi-trigger type.</param>
    /// <param name="explicitConditions">Whether to declare an explicit empty conditions block.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments("MultiTrigger", false)]
    [Arguments("MultiTrigger", true)]
    [Arguments("MultiDataTrigger", false)]
    [Arguments("MultiDataTrigger", true)]
    public async Task EmptyConditionsExecuteUnconditionalSetters(string kind, bool explicitConditions)
    {
        var conditions = explicitConditions ? $"<{kind}.Conditions />" : string.Empty;
        var markup = $$"""
            <UserControl Width="100">
              <UserControl.Resources>
                <Style x:Key="AlwaysStyle" TargetType="ProgressBar">
                  <Setter Property="Opacity" Value="1" />
                  <Style.Triggers><{{kind}}>{{conditions}}
                    <Setter Property="Opacity" Value="0.25" />
                  </{{kind}}></Style.Triggers>
                </Style>
              </UserControl.Resources>
              <ProgressBar x:Name="Track" Style="{StaticResource AlwaysStyle}" />
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            if (view.Track.Opacity != 0.25) return false;
            var style = view.Track.Style;
            if (style is null || !style.IsSealed) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            view.Track.IsEnabled = false;
            if (view.Track.Opacity != 0.25) return false;
            view.Track.Style = null;
            if (view.Track.Opacity != 1) return false;
            view.Track.Style = style;
            return view.Track.Opacity == 0.25;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
