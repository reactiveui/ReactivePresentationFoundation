// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies range-control type, property, and typed-event compilation.</summary>
public sealed class RangeControlCompilerTests
{
    /// <summary>Reports missing progress animation at the XAML source location.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndeterminateProgressReportsUnsupportedSemantics()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string Xaml = """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Test.RangeWindow">
                    <ProgressBar IsIndeterminate="True" />
                </Window>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "RangeWindow.xaml"), Xaml);
            var error = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, Path.Combine(directory, "obj"))).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(error);
            await Assert.That(error.Message).Contains("Indeterminate progress animation is not supported");
            await Assert.That(error.Message).Contains("RangeWindow.xaml(");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Emits range bounds, two-way binding and the exact typed value event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompilesRangeControlsAndValueChanged()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string Xaml = """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Test.RangeWindow">
                    <StackPanel>
                        <Slider x:Name="Setpoint" Minimum="-10" Maximum="50" SmallChange="0.5" LargeChange="5"
                                Value="{Binding Setpoint}" IsMoveToPointEnabled="True" ValueChanged="SetpointChanged" />
                        <ProgressBar Value="25" Orientation="Vertical" />
                    </StackPanel>
                </Window>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "RangeWindow.xaml"), Xaml);
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output);
            var generated = await File.ReadAllTextAsync(Path.Combine(output, "Test.RangeWindow.g.cs"));
            await Assert.That(generated).Contains("global::System.Windows.Controls.Slider");
            await Assert.That(generated).Contains("global::System.Windows.Controls.ProgressBar");
            await Assert.That(generated).Contains(".Minimum = -10d;");
            await Assert.That(generated).Contains(".SmallChange = 0.5d;");
            await Assert.That(generated).Contains(".IsMoveToPointEnabled = true;");
            await Assert.That(generated).Contains(".ValueChanged +=");
            await Assert.That(generated).Contains("SetBinding(\"Value\"");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
