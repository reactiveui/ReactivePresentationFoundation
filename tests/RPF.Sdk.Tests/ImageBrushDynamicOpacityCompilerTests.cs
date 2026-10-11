// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks compiled dynamic image-brush opacity.</summary>
public sealed class ImageBrushDynamicOpacityCompilerTests
{
    /// <summary>The source page for compiler fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles opacity resource expressions on keyed and inline brushes.</summary>
    /// <param name="resource">Whether the brush is a keyed resource.</param>
    /// <param name="template">Whether the brush is in a template.</param>
    /// <param name="key">The resource key markup.</param>
    /// <param name="expected">The emitted key expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "OpacityValue", "\"OpacityValue\"")]
    [Arguments(false, false, "ResourceKey=OpacityValue", "\"OpacityValue\"")]
    [Arguments(false, true, "OpacityValue", "\"OpacityValue\"")]
    [Arguments(false, false, "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    public async Task DynamicOpacityCompiles(bool resource, bool template, string key, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'" : "<Border.Background><ImageBrush";
        string closing = resource ? "</Grid.Resources>" : "</Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}} ImageSource="image.bmp" Opacity="{DynamicResource {{key}}}" />{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains("global::System.Windows.Media.Brush.OpacityProperty");
        await Assert.That(source).Contains($"new global::System.Windows.DynamicResourceExtension({expected}).ProvideValue(null!)");
    }

    /// <summary>Rejects malformed opacity resource markup.</summary>
    /// <param name="value">The invalid markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{DynamicResource }")]
    [Arguments("{DynamicResource ResourceKey=}")]
    [Arguments("{DynamicResource {Unknown Key}}")]
    [Arguments("{DynamicResource OpacityValue")]
    public async Task InvalidDynamicOpacityIsRejected(string value)
    {
        var element = XamlDocument.Parse($$"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="image.bmp" Opacity="{{value}}" /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
