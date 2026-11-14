// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes deferred resource references emitted in style setters.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Resolves shared setter resources per target and observes resource replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceSettersResolvePerTargetAndObserveReplacement()
    {
        const string markup = """
            <UserControl Width="100">
              <UserControl.Resources>
                <Style x:Key="AccentStyle" TargetType="ProgressBar">
                  <Setter Property="BorderBrush" Value="{DynamicResource ShiftAccent}" />
                </Style>
              </UserControl.Resources>
              <StackPanel>
                <ProgressBar x:Name="First" Style="{StaticResource AccentStyle}">
                  <ProgressBar.Resources><SolidColorBrush x:Key="ShiftAccent" Color="Red" /></ProgressBar.Resources>
                </ProgressBar>
                <ProgressBar x:Name="Second" Style="{StaticResource AccentStyle}">
                  <ProgressBar.Resources><SolidColorBrush x:Key="ShiftAccent" Color="Blue" /></ProgressBar.Resources>
                </ProgressBar>
              </StackPanel>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var first = (global::System.Windows.Media.SolidColorBrush)view.First.Resources["ShiftAccent"];
            var second = (global::System.Windows.Media.SolidColorBrush)view.Second.Resources["ShiftAccent"];
            if (!ReferenceEquals(view.First.BorderBrush, first) || !ReferenceEquals(view.Second.BorderBrush, second)) return false;
            var style = (global::System.Windows.Style)view.Resources["AccentStyle"];
            if (((global::System.Windows.Setter)style.Setters[0]).Value is not global::System.Windows.DynamicResourceExtension reference ||
                !Equals(reference.ResourceKey, "ShiftAccent")) return false;
            var replacement = new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Colors.Green);
            view.First.Resources["ShiftAccent"] = replacement;
            return ReferenceEquals(view.First.BorderBrush, replacement) && ReferenceEquals(view.Second.BorderBrush, second);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
