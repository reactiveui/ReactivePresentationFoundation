// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Compiles generated trigger bindings with unused local-function warnings treated as errors.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Compiles attribute, object, and aggregate bindings with no resource-consuming options.</summary>
    /// <param name="condition">Whether the binding belongs to a multi-data condition.</param>
    /// <param name="binding">The binding attribute or object declaration.</param>
    /// <returns>The actual compiled consumer assertions.</returns>
    [Test]
    [Arguments(false, "{Binding Busy}")]
    [Arguments(true, "{Binding Busy}")]
    [Arguments(false, "<Binding Path=\"Busy\" />")]
    [Arguments(true, "<Binding Path=\"Busy\" />")]
    [Arguments(false, "<MultiBinding StringFormat=\"{0}\"><Binding Path=\"Busy\" /><Binding Path=\"Busy\" /></MultiBinding>")]
    [Arguments(true, "<MultiBinding StringFormat=\"{0}\"><Binding Path=\"Busy\" /><Binding Path=\"Busy\" /></MultiBinding>")]
    public async Task ResourceFreeTriggerBindingsCompileWithoutUnusedFunctions(bool condition, string binding)
    {
        var kind = condition ? "Condition" : "DataTrigger";
        var comparison = binding.StartsWith('{')
            ? $"<{kind} Binding=\"{binding}\" Value=\"True\" />"
            : $"<{kind} Value=\"True\"><{kind}.Binding>{binding}</{kind}.Binding></{kind}>";
        var trigger = condition ? $"<MultiDataTrigger><MultiDataTrigger.Conditions>{comparison}</MultiDataTrigger.Conditions></MultiDataTrigger>" : comparison;
        var markup = $$"""
            <UserControl Width="100">
              <StackPanel><StackPanel.Resources>
                <Style x:Key="Observed" TargetType="ProgressBar"><Style.Triggers>{{trigger}}</Style.Triggers></Style>
              </StackPanel.Resources><ProgressBar x:Name="Track" Style="{StaticResource Observed}" /></StackPanel>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            return view.Track.Style?.Triggers.Count == 1;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
