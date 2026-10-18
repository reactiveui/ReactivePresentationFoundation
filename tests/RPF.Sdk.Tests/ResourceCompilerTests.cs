// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks library dictionary registration and custom control construction.</summary>
public sealed class ResourceCompilerTests
{
    /// <summary>Ensures color and linear-gradient resources retain nested DynamicResource expressions.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GradientResourcesCompileNestedDynamicColorReferences()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), """
                <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             x:Class="Host.View">
                  <UserControl.Resources>
                    <Color x:Key="DynamicAccentColor">#FF0EA5E9</Color>
                    <LinearGradientBrush x:Key="DynamicGradientBrush" StartPoint="0,0" EndPoint="1,0">
                      <GradientStop Color="{DynamicResource DynamicAccentColor}" Offset="0" />
                      <GradientStop Color="#FF8B5CF6" Offset="0.52" />
                      <GradientStop Color="#FFF59E0B" Offset="1" />
                    </LinearGradientBrush>
                  </UserControl.Resources>
                </UserControl>
                """);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Host");
            var source = await File.ReadAllTextAsync(Path.Combine(output, "Host.View.g.cs"));
            await Assert.That(source).Contains("[\"DynamicAccentColor\"] = global::System.Windows.Media.Color.Parse(\"#FF0EA5E9\")");
            await Assert.That(source).Contains("new global::System.Windows.DynamicResourceExtension(\"DynamicAccentColor\").ProvideValue(null!)");
            await Assert.That(source).Contains("global::System.Windows.Media.GradientStop.ColorProperty");
            await Assert.That(source).Contains(".GradientStops.Add(");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Ensures brush opacity is retained and unsupported attributes have source diagnostics.</summary>
    /// <param name="resource">The resource declaration.</param>
    /// <param name="valid">Whether the declaration is supported.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("<SolidColorBrush x:Key=\"Accent\" Color=\"Blue\" Opacity=\"0.5\" />", true)]
    [Arguments("<SolidColorBrush x:Key=\"Accent\" Color=\"Blue\" Unsupported=\"1\" />", false)]
    [Arguments("<Style x:Key=\"Accent\" TargetType=\"Button\" Unsupported=\"1\" />", false)]
    [Arguments("<ResourceDictionary Unsupported=\"1\" />", false)]
    [Arguments("<String x:Key=\"Accent\">Text</String>", false)]
    public async Task ResourceAttributesPreserveSupportedValuesOrReportSource(string resource, bool valid)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "Theme.xaml"), $"""
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                  {resource}
                </ResourceDictionary>
                """);
            var output = Path.Combine(directory, "obj");
            if (valid)
            {
                RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Library");
                var source = await File.ReadAllTextAsync(Path.Combine(output, "RpfResourceRegistry.g.cs"));
                await Assert.That(source).Contains("Opacity = 0.5d");
            }
            else
            {
                var exception = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Library")).Throws<InvalidDataException>();
                ArgumentNullException.ThrowIfNull(exception);
                await Assert.That(exception.Message).Contains("Theme.xaml(");
                await Assert.That(exception.Message).Contains("error RPF1001:");
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Ensures dictionaries register component URIs and rebase merged sources.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DictionaryRegistersLibraryComponentUriAndRelativeSources()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        var themes = Path.Combine(directory, "Themes");
        _ = Directory.CreateDirectory(themes);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(themes, "Colors.xaml"), """
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                  <SolidColorBrush x:Key="Accent" Color="#336699" />
                </ResourceDictionary>
                """);
            await File.WriteAllTextAsync(Path.Combine(themes, "Controls.xaml"), """
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                  <ResourceDictionary.MergedDictionaries><ResourceDictionary Source="Colors.xaml" /></ResourceDictionary.MergedDictionaries>
                  <Style TargetType="Button"><Setter Property="Background" Value="{StaticResource Accent}" /></Style>
                </ResourceDictionary>
                """);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output, "ControlLibrary");
            var registry = await File.ReadAllTextAsync(Path.Combine(output, "RpfResourceRegistry.g.cs"));
            await Assert.That(registry).Contains("!= global::System.Runtime.Loader.AssemblyLoadContext.Default) Register();");
            await Assert.That(registry).Contains("MethodImplOptions.NoInlining");
            await Assert.That(registry).Contains("if (_registered) return;");
            await Assert.That(registry).Contains("/ControlLibrary;component/Themes/Controls.xaml");
            await Assert.That(registry).Contains("Source = new global::System.Uri(\"/ControlLibrary;component/Themes/Colors.xaml\"");
            await Assert.That(registry).Contains("global::System.Windows.Controls.Button.BackgroundProperty");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Ensures custom library controls and resources compile inside a user control.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task UserControlConstructsReferencedLibraryControl()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), """
                <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:library="clr-namespace:Widgets.Controls;assembly=Widgets" x:Class="Host.View">
                  <UserControl.Resources>
                    <SolidColorBrush x:Key="Accent" Color="#336699" />
                    <Style x:Key="Action" TargetType="{x:Type Button}">
                      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
                        <Border Background="{StaticResource Accent}"><ContentPresenter Content="{TemplateBinding Content}" /></Border>
                      </ControlTemplate></Setter.Value></Setter>
                    </Style>
                  </UserControl.Resources>
                  <StackPanel><library:StatusCard x:Name="Card" Accent="#336699" Caption="Ready" Retries="3" /><CheckBox Content="Ready" IsChecked="True" /></StackPanel>
                </UserControl>
                """);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Host");
            var source = await File.ReadAllTextAsync(Path.Combine(output, "Host.View.g.cs"));
            await Assert.That(source).Contains("new global::Widgets.Controls.StatusCard()");
            await Assert.That(source).Contains("internal global::Widgets.Controls.StatusCard Card");
            await Assert.That(source).Contains("IsChecked = true");
            await Assert.That(source).Contains("this.Resources[\"Accent\"]");
            await Assert.That(source).Contains("SetTemplateBinding(");
            await Assert.That(source).Contains("XamlLiteralConverter.Set(");
            await Assert.That(source).Contains("static rpfTarget => rpfTarget.Accent = default!");
            await Assert.That(source).Contains("rpfTarget.Caption = rpfValue, \"Ready\")");
            await Assert.That(source).Contains("rpfTarget.Retries = rpfValue, \"3\")");

            var converter = await File.ReadAllTextAsync(Path.Combine(output, "RpfXamlLiteralConverter.g.cs"));
            await Assert.That(converter).Contains("TypeDescriptor.GetConverter(typeof(TValue)).ConvertFromInvariantString(text)");
            await Assert.That(converter).Contains("typeof(TValue) == typeof(string) || typeof(TValue) == typeof(object)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
