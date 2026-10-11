// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes Type-keyed property resource references.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Resolves Type keys and preserves dynamic replacement behavior.</summary>
    /// <param name="dynamic">Whether the reference observes resource changes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypeKeyedResourceAttributesResolveAndObserveReplacement(bool dynamic)
    {
        const string markup = """
            <UserControl Width="100">
              <UserControl.Resources>
                <SolidColorBrush x:Key="{x:Type Button}" Color="Red" />
              </UserControl.Resources>
              <ProgressBar x:Name="Track" BorderBrush="{StaticResource {x:Type Button}}" />
            </UserControl>
            """;
        var verify = $$"""
            var view = new View();
            view.InitializeComponent();
            var key = typeof(global::System.Windows.Controls.Button);
            var original = view.Resources[key];
            if (!ReferenceEquals(view.Track.BorderBrush, original)) return false;
            var replacement = new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Colors.Blue);
            view.Resources[key] = replacement;
            return ReferenceEquals(view.Track.BorderBrush, {{(dynamic ? "replacement" : "original")}});
            """;
        await Assert.That(await ExecuteAsync(dynamic ? markup.Replace("StaticResource", "DynamicResource", StringComparison.Ordinal) : markup, verify)).IsEqualTo(0);
    }
}
