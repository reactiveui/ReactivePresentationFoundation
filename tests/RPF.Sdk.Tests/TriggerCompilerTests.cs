// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies style and template trigger compilation and diagnostics.</summary>
public sealed class TriggerCompilerTests
{
    /// <summary>Verifies all four supported trigger shapes retain their conditions and setters.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CompilesStyleTriggersAndBindingOptions()
    {
        var source = await CompileAsync("""
            <Style TargetType="Button">
              <Style.Triggers>
                <Trigger Property="Button.IsEnabled" Value="False"><Setter Property="Opacity" Value="0.5" /></Trigger>
                <DataTrigger Binding="{Binding Ready, Mode=OneWay}" Value="True"><Setter Property="Content" Value="Ready" /></DataTrigger>
                <MultiTrigger><MultiTrigger.Conditions><Condition Property="IsEnabled" Value="True" /></MultiTrigger.Conditions>
                  <MultiTrigger.Setters><Setter Property="Content" Value="Enabled" /></MultiTrigger.Setters>
                </MultiTrigger>
                <MultiDataTrigger><MultiDataTrigger.Conditions><Condition Binding="{Binding Ready}" Value="True" /></MultiDataTrigger.Conditions>
                  <Setter Property="Content" Value="Ready" />
                </MultiDataTrigger>
              </Style.Triggers>
            </Style>
            """);
        await Assert.That(source).Contains("new global::System.Windows.Trigger()");
        await Assert.That(source).Contains("new global::System.Windows.DataTrigger()");
        await Assert.That(source).Contains("new global::System.Windows.MultiTrigger()");
        await Assert.That(source).Contains("new global::System.Windows.MultiDataTrigger()");
        await Assert.That(source).Contains("Mode = global::System.Windows.Data.BindingMode.OneWay");
        await Assert.That(source).Contains("Conditions.Add(new global::System.Windows.Condition");
        await Assert.That(source).Contains("global::System.Windows.Controls.Button.IsEnabledProperty; rpf");
        await Assert.That(source).Contains(".Value = false;");
    }

    /// <summary>Verifies template trigger setters use the named element's property owner.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CompilesTemplateTriggersWithNamedTargets()
    {
        var source = await CompileAsync("""
            <ControlTemplate x:Key="Action" TargetType="Button">
              <Border x:Name="Chrome" Background="Blue"><ContentPresenter /></Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Chrome" Property="Background" Value="Red" /></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        await Assert.That(source).Contains("global::System.Windows.Controls.Border.BackgroundProperty");
        await Assert.That(source).Contains("TargetName = \"Chrome\"");
        await Assert.That(source).Contains(".Triggers.Add(");
        await Assert.That(source).Contains(".Name = \"Chrome\"");
    }

    /// <summary>Verifies style triggers can observe an attached validation dependency property.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CompilesAttachedValidationPropertyTrigger()
    {
        var source = await CompileAsync("""
            <Style TargetType="TextBox">
              <Style.Triggers>
                <Trigger Property="Validation.HasError" Value="True">
                  <Setter Property="BorderThickness" Value="3" />
                </Trigger>
              </Style.Triggers>
            </Style>
            """);
        await Assert.That(source).Contains("global::System.Windows.Controls.Validation.HasErrorProperty");
        await Assert.That(source).Contains("global::System.Windows.Controls.TextBox.BorderThicknessProperty");
        await Assert.That(source).Contains(".Value = true;");
    }

    /// <summary>Verifies empty conjunctions retain unconditional setters in emitted styles.</summary>
    /// <param name="kind">The multi-trigger type.</param>
    /// <param name="explicitConditions">Whether to declare an explicit empty conditions block.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("MultiTrigger", false)]
    [Arguments("MultiTrigger", true)]
    [Arguments("MultiDataTrigger", false)]
    [Arguments("MultiDataTrigger", true)]
    public async Task CompilesEmptyMultiTriggerConditions(string kind, bool explicitConditions)
    {
        var conditions = explicitConditions ? $"<{kind}.Conditions />" : string.Empty;
        var source = await CompileAsync($$"""
            <Style TargetType="Button"><Style.Triggers>
              <{{kind}}>{{conditions}}<Setter Property="Opacity" Value="0.25" /></{{kind}}>
            </Style.Triggers></Style>
            """);
        await Assert.That(source).Contains($"new global::System.Windows.{kind}()");
        await Assert.That(source).Contains("global::System.Windows.Controls.Button.OpacityProperty");
        await Assert.That(source).Contains(".Triggers.Add(");
        await Assert.That(source).Contains(".Setters.Add(");
    }

    /// <summary>Verifies unsupported declarations fail with source-located compiler diagnostics.</summary>
    /// <param name="resource">The unsupported declaration.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><EventTrigger /></Style.Triggers></Style>")]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><MultiTrigger><MultiTrigger.Conditions><Setter /></MultiTrigger.Conditions></MultiTrigger></Style.Triggers></Style>")]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><DataTrigger Binding=\"{Binding Ready}\" Value=\"{Unknown}\" /></Style.Triggers></Style>")]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><Trigger Property=\"Bad-Name\" Value=\"True\" /></Style.Triggers></Style>")]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><Trigger Property=\"IsEnabled\" Value=\"invalid\" /></Style.Triggers></Style>")]
    [Arguments("<Style TargetType=\"Button\"><Style.Triggers><DataTrigger Binding=\"{Binding Ready}\" /></Style.Triggers></Style>")]
    [Arguments("<Style TargetType=\"Button\"><Setter Property=\"Content\" Value=\"X\" TargetName=\"Chrome\" /></Style>")]
    [Arguments("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border /><ControlTemplate.Triggers>" +
        "<Trigger Property=\"IsEnabled\" Value=\"True\"><Setter TargetName=\"Missing\" Property=\"Background\" Value=\"Red\" /></Trigger></ControlTemplate.Triggers></ControlTemplate>")]
    [Arguments("<ControlTemplate x:Key=\"T\"><StackPanel><Border x:Name=\"Same\" /><Border x:Name=\"Same\" /></StackPanel></ControlTemplate>")]
    public async Task RejectsUnsupportedTriggersWithSourceDiagnostics(string resource)
    {
        var exception = await Assert.That(async () => _ = await CompileAsync(resource)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Theme.xaml(");
        await Assert.That(exception.Message).Contains("error RPF1001:");
    }

    /// <summary>Compiles a temporary resource dictionary and reads its generated source.</summary>
    /// <param name="resource">The resource declarations.</param>
    /// <returns>The generated source.</returns>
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
