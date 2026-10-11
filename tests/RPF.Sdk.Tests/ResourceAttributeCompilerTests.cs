// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks string and Type resource keys on ordinary property attributes.</summary>
public sealed class ResourceAttributeCompilerTests
{
    /// <summary>Preserves key identity for both resource lookup modes.</summary>
    /// <param name="extension">The lookup extension.</param>
    /// <param name="key">The source key.</param>
    /// <param name="expression">The expected emitted key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("DynamicResource", "Accent", "\"Accent\"")]
    [Arguments("StaticResource", "Accent", "\"Accent\"")]
    [Arguments("DynamicResource", "ResourceKey=Accent", "\"Accent\"")]
    [Arguments("StaticResource", "ResourceKey = Accent", "\"Accent\"")]
    [Arguments("DynamicResource", "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments("StaticResource", "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments("DynamicResource", "ResourceKey={x:Type local:AccentKey}", "typeof(global::Library.AccentKey)")]
    [Arguments("StaticResource", "ResourceKey={x:Type local:AccentKey}", "typeof(global::Library.AccentKey)")]
    public async Task ResourceAttributesPreserveKeyIdentity(string extension, string key, string expression)
    {
        var markup = $"{{{extension} {key}}}";
        var root = XamlDocument.Parse($$"""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:local="clr-namespace:Library"
                    BorderBrush="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new("View.xaml"));
        _ = emitter.Emit(root, "this", false);
        var source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains(extension == "DynamicResource"
            ? $"SetResourceReference(global::System.Windows.Controls.Button.BorderBrushProperty, {expression})"
            : $"FindResource({expression})");
    }

    /// <summary>Reports malformed nested keys at the original source location.</summary>
    /// <param name="markup">The invalid lookup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("{DynamicResource {x:Type }}")]
    [Arguments("{StaticResource {x:Type missing:Button}}")]
    [Arguments("{StaticResource {x:Type local:Invalid-Type}}")]
    [Arguments("{StaticResource {x:Type a:b:c}}")]
    [Arguments("{DynamicResource {x:Type Button}}}")]
    [Arguments("{StaticResource }")]
    [Arguments("{DynamicResource ResourceKey=}")]
    [Arguments("{DynamicResource Accent")]
    public async Task InvalidResourceAttributesRetainDiagnostics(string markup)
    {
        var root = XamlDocument.Parse($$"""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" BorderBrush="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new("Invalid.xaml"));
        var exception = await Assert.That(() => emitter.Emit(root, "this", false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Invalid.xaml(");
        await Assert.That(exception.Message).Contains("error RPF1001:");
    }
}
