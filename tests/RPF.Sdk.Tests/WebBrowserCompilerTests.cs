// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies WebBrowser construction, URI source values, events, and unsupported style semantics.</summary>
public sealed class WebBrowserCompilerTests
{
    /// <summary>The source file compiled by each fixture.</summary>
    private const string BrowserXamlFile = "BrowserWindow.xaml";

    /// <summary>The generated browser source filename.</summary>
    private const string GeneratedBrowserFile = "Test.BrowserWindow.g.cs";

    /// <summary>Compiles browser controls with URI and CLR binding sources plus navigation events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompilesBrowserSourcesEventsAndIndependentInstances()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string xaml = """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Test.BrowserWindow">
                  <TabControl RetainsContent="True">
                    <TabItem Header="First">
                      <StackPanel>
                        <WebBrowser x:Name="FirstBrowser" Source="https://example.com/first" Navigating="OnNavigating" Navigated="OnNavigated" LoadCompleted="OnLoadCompleted" />
                        <WebBrowser x:Name="SecondBrowser" Source="../second.html" />
                      </StackPanel>
                    </TabItem>
                  </TabControl>
                </Window>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, BrowserXamlFile), xaml);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output);
            var generated = await File.ReadAllTextAsync(Path.Combine(output, GeneratedBrowserFile));

            await Assert.That(generated).Contains("global::System.Windows.Controls.WebBrowser FirstBrowser");
            await Assert.That(generated).Contains("global::System.Windows.Controls.WebBrowser SecondBrowser");
            await Assert.That(generated).Contains("var rpf3 = new global::System.Windows.Controls.WebBrowser();");
            await Assert.That(generated).Contains("var rpf4 = new global::System.Windows.Controls.WebBrowser();");
            await Assert.That(generated).Contains("rpf3.Source = new global::System.Uri(\"https://example.com/first\", global::System.UriKind.RelativeOrAbsolute)");
            await Assert.That(generated).Contains("rpf4.Source = new global::System.Uri(\"../second.html\", global::System.UriKind.RelativeOrAbsolute)");
            await Assert.That(generated).Contains("rpf3.Navigating +=");
            await Assert.That(generated).Contains("rpf3.Navigated +=");
            await Assert.That(generated).Contains("rpf3.LoadCompleted +=");
            await Assert.That(generated).Contains(".RetainsContent = true;");
            await Assert.That(generated).DoesNotContain("WebBrowser.SourceProperty");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Emits CLR property binding for a browser source and rejects the invalid dependency-property setter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SupportsClrSourceBindingAndDiagnosesStyleSetter()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string declarations = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
            const string bindingXaml = $"<Window {declarations} x:Class=\"Test.BrowserWindow\"><WebBrowser Source=\"{{Binding CurrentPage}}\" /></Window>";
            await File.WriteAllTextAsync(Path.Combine(directory, BrowserXamlFile), bindingXaml);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output);
            var generated = await File.ReadAllTextAsync(Path.Combine(output, GeneratedBrowserFile));
            await Assert.That(generated).Contains("SetBinding(\"Source\", new global::System.Windows.Data.Binding(\"CurrentPage\"))");

            const string styleXaml = $$"""
                <Window {{declarations}} x:Class="Test.BrowserWindow">
                  <Window.Resources>
                    <Style TargetType="{x:Type WebBrowser}"><Setter Property="Source" Value="https://example.com" /></Style>
                  </Window.Resources>
                </Window>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, BrowserXamlFile), styleXaml);
            var error = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, output)).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(error);
            await Assert.That(error.Message).Contains("WebBrowser.Source is a CLR property");
            await Assert.That(error.Message).Contains("BrowserWindow.xaml(");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Emits a URI cast for a static browser source resource and diagnoses dynamic resources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SupportsStaticSourceResourceAndDiagnosesDynamicResource()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string xaml = """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        xmlns:local="clr-namespace:RPF.Sdk.Tests;assembly=RPF.Sdk.Tests" x:Class="Test.BrowserWindow">
                  <Window.Resources><local:WebBrowserUriResource x:Key="BrowserSource" /></Window.Resources>
                  <WebBrowser Source="{StaticResource BrowserSource}" />
                </Window>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, BrowserXamlFile), xaml);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output);
            var generated = await File.ReadAllTextAsync(Path.Combine(output, GeneratedBrowserFile));
            await Assert.That(generated).Contains("new global::RPF.Sdk.Tests.WebBrowserUriResource()");
            await Assert.That(generated).Contains(".Source = (global::System.Uri)rpf1.FindResource(\"BrowserSource\")");
            await Assert.That(generated).DoesNotContain("WebBrowser.SourceProperty");

            const string dynamicXaml = """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Test.BrowserWindow">
                  <WebBrowser Source="{DynamicResource BrowserSource}" />
                </Window>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, BrowserXamlFile), dynamicXaml);
            var error = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, output)).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(error);
            await Assert.That(error.Message).Contains("WebBrowser.Source is a CLR property and does not support DynamicResource");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
