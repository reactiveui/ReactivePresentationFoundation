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

    /// <summary>Rejects a static resource that only the element itself declares, because XAML reads its attributes first.</summary>
    /// <param name="attribute">The attribute that uses the later resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Background=\"{StaticResource Card}\"")]
    [Arguments("Background=\"{StaticResource ResourceKey=Card}\"")]
    [Arguments("Tag=\"{Binding Missing, FallbackValue={StaticResource Card}}\"")]
    public async Task StaticResourceDeclaredByItsOwnElementIsNotFound(string attribute)
    {
        var markup = $"""
            <UserControl Width="100" {attribute}>
              <UserControl.Resources><SolidColorBrush x:Key="Card" Color="Red" /></UserControl.Resources>
              <ProgressBar x:Name="Track" />
            </UserControl>
            """;
        const string verify = """
            try { new View().InitializeComponent(); return false; }
            catch (global::System.Windows.ResourceReferenceKeyNotFoundException error) { return Equals(error.Key, "Card"); }
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Uses the enclosing value when an element declares the same key for its children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticResourceShadowedByItsOwnElementUsesTheEnclosingValue()
    {
        const string markup = """
            <UserControl Width="100">
              <UserControl.Resources><SolidColorBrush x:Key="Card" Color="Red" /></UserControl.Resources>
              <Border x:Name="Outer" Background="{StaticResource Card}">
                <Border.Resources><ResourceDictionary><SolidColorBrush x:Key="Card" Color="Blue" /></ResourceDictionary></Border.Resources>
                <ProgressBar x:Name="Track" Background="{StaticResource Card}" />
              </Border>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            return ReferenceEquals(view.Outer.Background, view.Resources["Card"]) && ReferenceEquals(view.Track.Background, view.Outer.Resources["Card"]);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
