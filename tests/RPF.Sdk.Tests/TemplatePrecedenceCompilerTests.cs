// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies template attributes retain dependency-property precedence.</summary>
public sealed class TemplatePrecedenceCompilerTests
{
    /// <summary>Template literals, resources, and bindings use template value storage.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TemplateAttributesUseTemplateStorageAndKeepNamesAsClrAssignments()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "Theme.xaml"), """
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                  <SolidColorBrush x:Key="Accent" Color="Red" />
                  <ControlTemplate x:Key="T" TargetType="Button">
                    <StackPanel Background="Red">
                      <Border x:Name="Chrome" BorderThickness="2" Padding="3" CornerRadius="4"
                              Background="{StaticResource Accent}" BorderBrush="{DynamicResource Accent}">
                        <TextBlock Text="{Binding Caption}" Foreground="{TemplateBinding Foreground}" Width="12" />
                      </Border>
                    </StackPanel>
                  </ControlTemplate>
                </ResourceDictionary>
                """);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Library");
            var source = await File.ReadAllTextAsync(Path.Combine(output, "RpfResourceRegistry.g.cs"));
            await Assert.That(source).Contains(".SetTemplateValue(global::System.Windows.Controls.StackPanel.BackgroundProperty,");
            await Assert.That(source).Contains(".SetTemplateValue(global::System.Windows.Controls.Border.BackgroundProperty,");
            await Assert.That(source).Contains(".SetTemplateValue(global::System.Windows.Controls.Border.BorderThicknessProperty,");
            await Assert.That(source).Contains(".SetTemplateValue(global::System.Windows.Controls.Border.PaddingProperty,");
            await Assert.That(source).Contains(".SetTemplateValue(global::System.Windows.Controls.Border.CornerRadiusProperty,");
            await Assert.That(source).Contains(".SetTemplateResourceReference(global::System.Windows.Controls.Border.BorderBrushProperty,");
            await Assert.That(source).Contains(".SetTemplateBinding(\"Text\",");
            await Assert.That(source).Contains(".SetTemplateBinding(\"Foreground\",");
            await Assert.That(source).Contains(".SetTemplateValue(global::System.Windows.Controls.TextBlock.WidthProperty,");
            await Assert.That(source).Contains(".Name = \"Chrome\";");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
