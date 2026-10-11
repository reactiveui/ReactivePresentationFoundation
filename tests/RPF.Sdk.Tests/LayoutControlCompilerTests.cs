// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies grid tracks and selection controls in existing WPF XAML.</summary>
public sealed class LayoutControlCompilerTests
{
    /// <summary>Compiles fixed, auto and proportional tracks with attached cells.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GridTracksPreserveUnitsAndSpans()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="2*"/></Grid.RowDefinitions>
              <Grid.ColumnDefinitions><ColumnDefinition Width="100"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
              <TextBlock Text="Cell" Grid.Row="1" Grid.ColumnSpan="2"/>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("Layout.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(".RowDefinitions.Add(");
        await Assert.That(generated).Contains(".ColumnDefinitions.Add(");
        await Assert.That(generated).Contains("global::System.Windows.GridLength.Auto");
        await Assert.That(generated).Contains("GridLength(2d, global::System.Windows.GridUnitType.Star)");
        await Assert.That(generated).Contains("GridLength(100d, global::System.Windows.GridUnitType.Pixel)");
        await Assert.That(generated).Contains("Grid.SetRow(");
        await Assert.That(generated).Contains("Grid.SetColumnSpan(");
    }

    /// <summary>Compiles selector literals, bindings and routed events inside a wrapping layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionControlCompilesNativePropertyTypes()
    {
        var element = XamlDocument.Parse("""
            <WrapPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" ItemWidth="100" ItemHeight="24">
              <ComboBox SelectedIndex="-1" IsEditable="True" IsTextSearchEnabled="True" IsDropDownOpen="False"
                        SelectedItem="{Binding Selected}" SelectionChanged="SelectionUpdated" TextSearch.TextPath="Title">
                <ComboBoxItem Content="First"/><ComboBoxItem Content="Second"/>
              </ComboBox>
            </WrapPanel>
            """);
        var emitter = new XamlEmitter(new("Selection.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(".ItemWidth = 100d;");
        await Assert.That(generated).Contains(".SelectedIndex = -1;");
        await Assert.That(generated).Contains(".IsEditable = true;");
        await Assert.That(generated).Contains(".IsDropDownOpen = false;");
        await Assert.That(generated).Contains(".SelectionChanged +=");
        await Assert.That(generated).Contains("SetBinding(\"SelectedItem\"");
        await Assert.That(generated).Contains("TextSearch.SetTextPath(");
        await Assert.That(generated).Contains(".Items.Add(");
        await Assert.That(generated).Contains(".Children.Add(");
    }
}
