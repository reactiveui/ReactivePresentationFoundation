// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies each multi-condition source retains its own template owner and metadata.</summary>
public sealed class ConditionSourceNameCompilerTests
{
    /// <summary>The diagnostic for names outside the owning template's visual scope.</summary>
    private const string InvalidSourceDiagnostic = "Trigger SourceName requires a named template element.";

    /// <summary>Compiles two named sources and an omitted self source with independent typed values.</summary>
    /// <param name="nameAttribute">The equivalent template name declaration.</param>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    [Arguments("x:Name")]
    [Arguments("Name")]
    public async Task CompilesIndependentNamedAndSelfConditions(string nameAttribute)
    {
        var source = await CompileAsync($$"""
            <ControlTemplate x:Key="T" TargetType="Button">
              <StackPanel><ProgressBar {{nameAttribute}}="Track" /><Border {{nameAttribute}}="Chrome" /></StackPanel>
              <ControlTemplate.Triggers><MultiTrigger><MultiTrigger.Conditions>
                <Condition SourceName="Track" Property="IsIndeterminate" Value="True" />
                <Condition SourceName="Chrome" Property="Opacity" Value="0.25" />
                <Condition Property="IsEnabled" Value="False" />
              </MultiTrigger.Conditions><Setter Property="Opacity" Value="0.5" />
                <Setter TargetName="Track" Property="Value" Value="42" />
              </MultiTrigger></ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        await Assert.That(source).Contains("Property = global::System.Windows.Controls.ProgressBar.IsIndeterminateProperty, Value = true, SourceName = \"Track\"");
        await Assert.That(source).Contains("Property = global::System.Windows.Controls.Border.OpacityProperty, Value = 0.25d, SourceName = \"Chrome\"");
        await Assert.That(source).Contains("Property = global::System.Windows.Controls.Button.IsEnabledProperty, Value = false }");
        await Assert.That(source).Contains("global::System.Windows.Controls.Button.OpacityProperty, 0.5d");
        await Assert.That(source).Contains("global::System.Windows.Controls.ProgressBar.ValueProperty, 42d) { TargetName = \"Track\"");
    }

    /// <summary>Preserves the visual root name and an explicit property owner over its declared type.</summary>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    public async Task QualifiedOwnerWinsForNamedTemplateRoot()
    {
        var source = await CompileAsync("""
            <ControlTemplate x:Key="T" TargetType="Button"><Border Name="Chrome" />
              <ControlTemplate.Triggers><MultiTrigger><MultiTrigger.Conditions>
                <Condition SourceName="Chrome" Property="Validation.HasError" Value="True" />
              </MultiTrigger.Conditions></MultiTrigger></ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        await Assert.That(source).Contains("Property = global::System.Windows.Controls.Validation.HasErrorProperty, Value = true, SourceName = \"Chrome\"");
    }

    /// <summary>Retains binding options, scalar comparison values, setters, and an explicit empty data source.</summary>
    /// <returns>The asynchronous compiler assertions.</returns>
    [Test]
    public async Task PreservesDataConditionShapeAndEmptySourceName()
    {
        var source = await CompileAsync("""
            <Style TargetType="Button"><Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>
              <Condition Binding="{Binding Ready, Mode=OneWay}" Value="True" />
              <Condition Binding="{Binding Busy}" Value="False" SourceName="" />
            </MultiDataTrigger.Conditions><Setter Property="Content" Value="Ready" /></MultiDataTrigger></Style.Triggers></Style>
            """);
        await Assert.That(source).Contains("Conditions.Add(new global::System.Windows.Condition { Binding = new global::System.Windows.Data.Binding(\"Ready\")");
        await Assert.That(source).Contains("Mode = global::System.Windows.Data.BindingMode.OneWay");
        await Assert.That(source).Contains("Value = \"True\" }");
        await Assert.That(source).Contains("Value = \"False\", SourceName = \"\" }");
        await Assert.That(source).Contains("global::System.Windows.Controls.Button.ContentProperty, \"Ready\"");
    }

    /// <summary>Rejects unknown, empty, and differently cased template source names.</summary>
    /// <param name="sourceName">The invalid exact source name.</param>
    /// <returns>The asynchronous diagnostic assertions.</returns>
    [Test]
    [Arguments("Missing")]
    [Arguments("")]
    [Arguments("chrome")]
    public async Task RejectsUnknownConditionSources(string sourceName)
    {
        var resource = $$"""
            <ControlTemplate x:Key="T" TargetType="Button"><Border x:Name="Chrome" />
              <ControlTemplate.Triggers><MultiTrigger><MultiTrigger.Conditions>
                <Condition SourceName="{{sourceName}}" Property="Opacity" Value="1" />
              </MultiTrigger.Conditions></MultiTrigger></ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        await AssertSourceDiagnosticAsync(resource, InvalidSourceDiagnostic);
    }

    /// <summary>Rejects a named condition outside a template's visual scope.</summary>
    /// <param name="resource">The declaration containing an inaccessible name.</param>
    /// <returns>The asynchronous diagnostic assertions.</returns>
    [Test]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><MultiTrigger><MultiTrigger.Conditions>" +
        "<Condition SourceName=\"Chrome\" Property=\"Opacity\" Value=\"1\" />" +
        "</MultiTrigger.Conditions></MultiTrigger></Style.Triggers></Style>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Button><Button.Template>" +
        "<ControlTemplate TargetType=\"Button\"><Border Name=\"Chrome\" /></ControlTemplate></Button.Template></Button>" +
        "<ControlTemplate.Triggers><MultiTrigger><MultiTrigger.Conditions><Condition SourceName=\"Chrome\" Property=\"Opacity\" Value=\"1\" />" +
        "</MultiTrigger.Conditions></MultiTrigger></ControlTemplate.Triggers></ControlTemplate>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border><Border.Resources>" +
        "<DataTemplate x:Key=\"Row\"><Border x:Name=\"Chrome\" /></DataTemplate></Border.Resources></Border>" +
        "<ControlTemplate.Triggers><MultiTrigger><MultiTrigger.Conditions><Condition SourceName=\"Chrome\" Property=\"Opacity\" Value=\"1\" />" +
        "</MultiTrigger.Conditions></MultiTrigger></ControlTemplate.Triggers></ControlTemplate>")]
    public Task RejectsNamesOutsideOwningTemplate(string resource) =>
        AssertSourceDiagnosticAsync(resource, InvalidSourceDiagnostic);

    /// <summary>Rejects nonempty data-condition sources with an explicit diagnostic.</summary>
    /// <returns>The asynchronous diagnostic assertions.</returns>
    [Test]
    public async Task RejectsNonemptyDataConditionSource()
    {
        const string resource = """
            <ControlTemplate x:Key="T" TargetType="Button"><Border Name="Chrome" />
              <ControlTemplate.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>
                <Condition Binding="{Binding Ready}" Value="True" SourceName="Chrome" />
              </MultiDataTrigger.Conditions></MultiDataTrigger></ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        await AssertSourceDiagnosticAsync(resource, "MultiDataTrigger Condition SourceName must be empty or omitted.");
    }

    /// <summary>Checks the source location and intentional source-name diagnostic.</summary>
    /// <param name="resource">The invalid resource declaration.</param>
    /// <param name="diagnostic">The explicit expected diagnostic.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSourceDiagnosticAsync(string resource, string diagnostic)
    {
        var exception = await Assert.That(async () => _ = await CompileAsync(resource)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Theme.xaml(");
        await Assert.That(exception.Message).Contains("error RPF1001:");
        await Assert.That(exception.Message).Contains(diagnostic);
    }

    /// <summary>Compiles an isolated dictionary using the actual resource compiler.</summary>
    /// <param name="resource">The resource declarations.</param>
    /// <returns>The generated C# source.</returns>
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
