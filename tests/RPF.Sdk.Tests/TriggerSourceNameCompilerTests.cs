// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies named template sources retain property owners, values, and diagnostics.</summary>
public sealed class TriggerSourceNameCompilerTests
{
    /// <summary>The emitted assignment naming the Chrome condition source.</summary>
    private const string ChromeSourceNameAssignment = ".SourceName = \"Chrome\";";

    /// <summary>Uses each named child's declared type while retaining the owning control's setter context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompilesNamedSourcesWithDeclaredOwnersAndTypedValues()
    {
        var source = await CompileAsync("""
            <ControlTemplate x:Key="T" TargetType="Button">
              <StackPanel><ProgressBar x:Name="Track" /><Border Name="Chrome" /></StackPanel>
              <ControlTemplate.Triggers>
                <Trigger SourceName="Track" Property="IsIndeterminate" Value="True">
                  <Setter Property="Opacity" Value="0.5" />
                </Trigger>
                <Trigger SourceName="Chrome" Property="Opacity" Value="0.25">
                  <Setter TargetName="Track" Property="Value" Value="42" />
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        await Assert.That(source).Contains(".SourceName = \"Track\";");
        await Assert.That(source).Contains(ChromeSourceNameAssignment);
        await Assert.That(source).Contains("global::System.Windows.Controls.ProgressBar.IsIndeterminateProperty;");
        await Assert.That(source).Contains("global::System.Windows.Controls.Border.OpacityProperty;");
        await Assert.That(source).Contains(".Value = true;");
        await Assert.That(source).Contains(".Value = 0.25d;");
        await Assert.That(source).Contains("global::System.Windows.Controls.Button.OpacityProperty");
        await Assert.That(source).Contains("global::System.Windows.Controls.ProgressBar.ValueProperty");
        await Assert.That(source).Contains("TargetName = \"Track\"");
    }

    /// <summary>Retains the outer visual root's own declared name and type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompilesNamedTemplateRoot()
    {
        var source = await CompileAsync("""
            <ControlTemplate x:Key="T" TargetType="Button">
              <Border x:Name="Chrome" />
              <ControlTemplate.Triggers>
                <Trigger SourceName="Chrome" Property="Opacity" Value="0.25" />
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        await Assert.That(source).Contains(ChromeSourceNameAssignment);
        await Assert.That(source).Contains("global::System.Windows.Controls.Border.OpacityProperty;");
    }

    /// <summary>Preserves an explicit dependency-property owner ahead of the source's declared type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QualifiedPropertyOwnerTakesPrecedenceOverNamedType()
    {
        var source = await CompileAsync("""
            <ControlTemplate x:Key="T" TargetType="Button">
              <Border x:Name="Chrome" />
              <ControlTemplate.Triggers>
                <Trigger SourceName="Chrome" Property="Validation.HasError" Value="True" />
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        await Assert.That(source).Contains(ChromeSourceNameAssignment);
        await Assert.That(source).Contains("global::System.Windows.Controls.Validation.HasErrorProperty;");
        await Assert.That(source).Contains(".Value = true;");
    }

    /// <summary>Rejects unknown, empty, and non-template names with an explicit source diagnostic.</summary>
    /// <param name="resource">The invalid resource declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><Trigger SourceName=\"Chrome\" Property=\"IsEnabled\" Value=\"True\" /></Style.Triggers></Style>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border x:Name=\"Chrome\" />" +
        "<ControlTemplate.Triggers><Trigger SourceName=\"Missing\" Property=\"Opacity\" Value=\"1\" />" +
        "</ControlTemplate.Triggers></ControlTemplate>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border x:Name=\"Chrome\" />" +
        "<ControlTemplate.Triggers><Trigger SourceName=\"\" Property=\"Opacity\" Value=\"1\" />" +
        "</ControlTemplate.Triggers></ControlTemplate>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Button><Button.Template>" +
        "<ControlTemplate TargetType=\"Button\"><Border x:Name=\"Nested\" /></ControlTemplate>" +
        "</Button.Template></Button><ControlTemplate.Triggers><Trigger SourceName=\"Nested\" " +
        "Property=\"Opacity\" Value=\"1\" /></ControlTemplate.Triggers></ControlTemplate>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border><Border.Resources>" +
        "<DataTemplate x:Key=\"Row\"><Border Name=\"Nested\" /></DataTemplate></Border.Resources>" +
        "</Border><ControlTemplate.Triggers><Trigger SourceName=\"Nested\" Property=\"Opacity\" " +
        "Value=\"1\" /></ControlTemplate.Triggers></ControlTemplate>")]
    public async Task RejectsSourcesOutsideKnownTemplateNames(string resource)
    {
        var exception = await Assert.That(async () => _ = await CompileAsync(resource)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Theme.xaml(");
        await Assert.That(exception.Message).Contains("error RPF1001:");
        await Assert.That(exception.Message).Contains("Trigger SourceName requires a named template element.");
    }

    /// <summary>Leaves named sources unsupported on binding and multi-condition declarations.</summary>
    /// <param name="trigger">The unsupported trigger declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<DataTrigger SourceName=\"Chrome\" Binding=\"{Binding Ready}\" Value=\"True\" />")]
    [Arguments("<MultiTrigger SourceName=\"Chrome\" />")]
    [Arguments("<MultiDataTrigger SourceName=\"Chrome\" />")]
    [Arguments("<MultiTrigger><MultiTrigger.Conditions><Condition SourceName=\"Chrome\" Property=\"Opacity\" Value=\"1\" /></MultiTrigger.Conditions></MultiTrigger>")]
    public async Task RejectsSourcesOnOtherTriggerShapes(string trigger)
    {
        var resource = $"<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border x:Name=\"Chrome\" /><ControlTemplate.Triggers>{trigger}</ControlTemplate.Triggers></ControlTemplate>";
        var exception = await Assert.That(async () => _ = await CompileAsync(resource)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Theme.xaml(");
        await Assert.That(exception.Message).Contains("SourceName");
    }

    /// <summary>Compiles an isolated dictionary through the actual resource compiler.</summary>
    /// <param name="resource">The resource declarations.</param>
    /// <returns>The emitted C# source.</returns>
    private static async Task<string> CompileAsync(string resource)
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
            RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Library");
            return await File.ReadAllTextAsync(Path.Combine(output, "RpfResourceRegistry.g.cs"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
