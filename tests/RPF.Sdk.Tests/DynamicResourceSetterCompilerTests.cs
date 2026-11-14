// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks deferred setter resource generation and malformed resource diagnostics.</summary>
public sealed class DynamicResourceSetterCompilerTests
{
    /// <summary>Preserves dynamic references without resolving them in the declaring dictionary.</summary>
    /// <param name="markup">The resource markup.</param>
    /// <param name="diagnostic">The expected diagnostic, or an empty string for valid markup.</param>
    /// <param name="keyExpression">The emitted key expression for valid markup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("{DynamicResource ShiftAccent}", "", "\"ShiftAccent\"")]
    [Arguments("{DynamicResource ResourceKey=ShiftAccent}", "", "\"ShiftAccent\"")]
    [Arguments("{DynamicResource {x:Type Button}}", "", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments("{DynamicResource ResourceKey={x:Type local:AccentKey}}", "", "typeof(global::Library.AccentKey)")]
    [Arguments("{DynamicResource ShiftAccent", "closing brace", "")]
    [Arguments("{DynamicResource }", "string key", "")]
    [Arguments("{DynamicResource {x:Type }}", "valid x:Type key", "")]
    [Arguments("{DynamicResource {x:Type missing:Button}}", "valid x:Type key", "")]
    [Arguments("{DynamicResource {x:Type Button}", "string key", "")]
    [Arguments("{DynamicResource {x:Type Button}}}", "valid x:Type key", "")]
    public async Task DynamicResourceSettersPreserveDeferredValuesOrDiagnoseMalformedMarkup(string markup, string diagnostic, string keyExpression)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "Theme.xaml"), $$"""
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                    xmlns:local="clr-namespace:Library">
                  <Style TargetType="Button"><Setter Property="BorderBrush" Value="{{markup}}" /></Style>
                </ResourceDictionary>
                """);
            var output = Path.Combine(directory, "obj");
            if (diagnostic.Length == 0)
            {
                RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Library");
                var source = await File.ReadAllTextAsync(Path.Combine(output, "RpfResourceRegistry.g.cs"));
                await Assert.That(source).Contains("new global::System.Windows.Setter(global::System.Windows.Controls.Button.BorderBrushProperty, " +
                    $"new global::System.Windows.DynamicResourceExtension({keyExpression}))");
            }
            else
            {
                var exception = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Library")).Throws<InvalidDataException>();
                ArgumentNullException.ThrowIfNull(exception);
                await Assert.That(exception.Message).Contains("Theme.xaml(");
                await Assert.That(exception.Message).Contains("error RPF1001:");
                await Assert.That(exception.Message).Contains(diagnostic);
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
