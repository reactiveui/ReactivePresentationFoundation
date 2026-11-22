// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks named static-resource keys on image-brush source attributes.</summary>
public sealed class ImageBrushNamedResourceCompilerTests
{
    /// <summary>The source page used in the fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles named string and type keys in supported brush contexts.</summary>
    /// <param name="resource">Whether the brush is a keyed resource.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <param name="property">The source attribute spelling.</param>
    /// <param name="key">The named key expression.</param>
    /// <param name="expected">The emitted key expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "ImageSource", "Picture", "\"Picture\"")]
    [Arguments(false, false, "ImageSource", "Picture", "\"Picture\"")]
    [Arguments(false, true, "ImageSource", "Picture", "\"Picture\"")]
    [Arguments(true, false, "ImageBrush.ImageSource", "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments(false, false, "ImageBrush.ImageSource", "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments(false, true, "ImageBrush.ImageSource", "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    public async Task NamedStaticResourceCompiles(bool resource, bool template, string property, string key, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'" : "<Border.Background><ImageBrush";
        string closing = resource ? "</Grid.Resources>" : "</Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}} {{property}}="{StaticResource ResourceKey={{key}}}" />{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains(expected);
        await Assert.That(source).DoesNotContain("ResourceKey=");
    }

    /// <summary>Rejects malformed named keys.</summary>
    /// <param name="value">The invalid resource markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{StaticResource ResourceKey=}")]
    [Arguments("{StaticResource ResourceKey={Unknown Key}}")]
    [Arguments("{StaticResource ResourceKey=Picture")]
    public async Task InvalidNamedKeyIsRejected(string value)
    {
        var element = XamlDocument.Parse($$"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="{{value}}" /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
