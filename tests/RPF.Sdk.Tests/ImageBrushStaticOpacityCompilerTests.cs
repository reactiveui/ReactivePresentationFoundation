// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks compiled static image-brush opacity resources.</summary>
public sealed class ImageBrushStaticOpacityCompilerTests
{
    /// <summary>The source page for compiler fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles static opacity with resource and template lookup timing.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is in a template.</param>
    /// <param name="key">The static resource key.</param>
    /// <param name="expected">The generated key expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "OpacityValue", "\"OpacityValue\"")]
    [Arguments(false, false, "ResourceKey=OpacityValue", "\"OpacityValue\"")]
    [Arguments(false, true, "OpacityValue", "\"OpacityValue\"")]
    [Arguments(false, false, "ResourceKey={x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    public async Task StaticOpacityCompiles(bool resource, bool template, string key, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'" : "<Border.Background><ImageBrush";
        string closing = resource ? "</Grid.Resources>" : "</Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}} ImageSource="image.bmp" Opacity="{StaticResource {{key}}}" />{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = resource || template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        await Assert.That(source).Contains(".Opacity = (double)(");
        await Assert.That(source).Contains(expected);
    }

    /// <summary>Rejects malformed static opacity resources.</summary>
    /// <param name="value">The invalid markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{StaticResource }")]
    [Arguments("{StaticResource ResourceKey=}")]
    [Arguments("{StaticResource {Unknown Key}}")]
    [Arguments("{StaticResource OpacityValue")]
    public async Task InvalidStaticOpacityIsRejected(string value)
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
