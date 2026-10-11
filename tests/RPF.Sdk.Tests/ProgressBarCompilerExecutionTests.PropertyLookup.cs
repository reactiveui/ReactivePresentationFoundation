// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes ordinary property bindings with strict generated-source unused-function checks.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Compiles literal lookalikes without emitting an unused lexical local function.</summary>
    /// <param name="kind">The binding object kind.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments("Binding")]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task ResourceFreePropertyBindingsCompile(string kind)
    {
        var child = kind == "Binding" ? string.Empty : "<Binding Path=\"Busy\" />";
        var options = kind == "Binding" ? "Path=\"Busy\"" : string.Empty;
        var markup = $$"""
            <UserControl Width="100"><StackPanel><ProgressBar x:Name="Track">
              <ProgressBar.IsIndeterminate><{{kind}} {{options}} StringFormat="rpf4(&quot;Key&quot;)">{{child}}</{{kind}}></ProgressBar.IsIndeterminate>
            </ProgressBar></StackPanel></UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            return global::System.Windows.Data.BindingOperations.GetBindingBase(
                view.Track, global::System.Windows.Controls.ProgressBar.IsIndeterminateProperty) is not null;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Resolves multiple real parent and child resources before generated ancestors are attached.</summary>
    /// <param name="priority">Whether the aggregate chooses a priority child instead of formatting all children.</param>
    /// <returns>The actual lexical resource and target assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyAggregatesShareRealNestedResources(bool priority)
    {
        var kind = priority ? "PriorityBinding" : "MultiBinding";
        var format = priority ? string.Empty : "StringFormat=\"{}{0}/{1}\"";
        var markup = $$"""
            <UserControl Width="100"><UserControl.Resources><x:String x:Key="Outer">outer</x:String></UserControl.Resources>
              <StackPanel><StackPanel.Resources><x:String x:Key="Local">local</x:String></StackPanel.Resources>
                <TextBlock x:Name="Output"><TextBlock.Text>
                  <{{kind}} {{format}} FallbackValue="{StaticResource Outer}" TargetNullValue="{StaticResource Local}">
                    <Binding Source="{StaticResource Local}" /><Binding Source="{StaticResource Outer}" />
                  </{{kind}}>
                </TextBlock.Text></TextBlock>
              </StackPanel>
            </UserControl>
            """;
        var verify = $$"""
            var view = new View();
            view.InitializeComponent();
            var definition = global::System.Windows.Data.BindingOperations.GetBindingBase(
                view.Output, global::System.Windows.Controls.TextBlock.TextProperty);
            return definition?.FallbackValue is string fallback && fallback == "outer" &&
                definition.TargetNullValue is string targetNull && targetNull == "local" && view.Output.Text == "{{(priority ? "local" : "local/outer")}}";
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Compiles two resource options on one Binding with their actual public converter type.</summary>
    /// <returns>The actual generated source and converter assertions.</returns>
    [Test]
    public async Task SinglePropertyBindingSharesSourceAndConverterLookup()
    {
        const string markup = """
            <UserControl Width="100" xmlns:controls="clr-namespace:System.Windows.Controls">
              <UserControl.Resources><x:String x:Key="Source">outer</x:String></UserControl.Resources>
              <StackPanel><StackPanel.Resources>
                <controls:BooleanToVisibilityConverter x:Key="Converter" />
              </StackPanel.Resources><ProgressBar x:Name="Track"><ProgressBar.Visibility>
                <Binding Source="{StaticResource Source}" Converter="{StaticResource Converter}" />
              </ProgressBar.Visibility></ProgressBar></StackPanel>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var definition = global::System.Windows.Data.BindingOperations.GetBinding(
                view.Track, global::System.Windows.UIElement.VisibilityProperty);
            return definition?.Source is string source && source == "outer" &&
                definition.Converter is global::System.Windows.Controls.BooleanToVisibilityConverter &&
                view.Track.Visibility == global::System.Windows.Visibility.Collapsed;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Checks escaped parent policies through the actual generated binding definition.</summary>
    /// <param name="kind">The aggregate binding kind.</param>
    /// <returns>The actual retained policy assertions.</returns>
    [Test]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task EscapedPropertyPoliciesExecute(string kind)
    {
        var markup = $$"""
            <UserControl Width="100"><TextBlock x:Name="Output"><TextBlock.Text>
              <{{kind}} StringFormat="{}{0}" FallbackValue="{}{StaticResource Missing}" TargetNullValue="{}{x:Null}">
                <Binding Path="Missing" />
              </{{kind}}>
            </TextBlock.Text></TextBlock></UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var definition = global::System.Windows.Data.BindingOperations.GetBindingBase(
                view.Output, global::System.Windows.Controls.TextBlock.TextProperty);
            return definition?.FallbackValue is string fallback && fallback == "{StaticResource Missing}" &&
                definition.TargetNullValue is string targetNull && targetNull == "{x:Null}";
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
