// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes compiled initialization markup against genuine portable element contracts.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>Compiles nested object-element converters and preserves nearest-scope selection before visual attachment.</summary>
    /// <param name="localConverter">Whether the Grid shadows the root converter resource.</param>
    /// <returns>The actual generated-consumer compilation and binding observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedBindingConverterCompilesAndUsesLexicalResources(bool localConverter)
    {
        var gridResources = localConverter
            ? "<Grid.Resources><controls:BooleanToVisibilityConverter x:Key=\"VisibilityConverter\" /></Grid.Resources>"
            : string.Empty;
        var markup = $$"""
            <UserControl xmlns:controls="clr-namespace:System.Windows.Controls;assembly=PresentationFramework">
              <UserControl.Resources>
                <controls:BooleanToVisibilityConverter x:Key="VisibilityConverter" />
              </UserControl.Resources>
              <Grid x:Name="Panel">
                {{gridResources}}
                <TextBlock x:Name="Leaf" IsEnabled="False">
                  <TextBlock.Visibility>
                    <Binding Path="IsEnabled" RelativeSource="{RelativeSource Self}" Converter="{StaticResource VisibilityConverter}" />
                  </TextBlock.Visibility>
                </TextBlock>
              </Grid>
            </UserControl>
            """;
        var expected = localConverter ? "view.Panel.Resources" : "view.Resources";
        var verify = $$"""
            var view = new View();
            view.InitializeComponent();
            var binding = global::System.Windows.Data.BindingOperations.GetBinding(view.Leaf, global::System.Windows.UIElement.VisibilityProperty);
            if (binding is null || !ReferenceEquals(binding.Converter, {{expected}}["VisibilityConverter"])) return false;
            if (view.Leaf.Visibility != global::System.Windows.Visibility.Collapsed) return false;
            view.Leaf.IsEnabled = true;
            return view.Leaf.Visibility == global::System.Windows.Visibility.Visible;
            """;

        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }
}
