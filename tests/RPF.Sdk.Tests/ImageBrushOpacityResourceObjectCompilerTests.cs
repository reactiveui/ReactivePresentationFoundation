// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks resource extension objects on image-brush opacity.</summary>
public sealed class ImageBrushOpacityResourceObjectCompilerTests
{
    /// <summary>The source page for compiler fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles static and dynamic opacity objects in supported contexts.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is in a template.</param>
    /// <param name="extension">The resource extension type.</param>
    /// <param name="expected">The generated assignment.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "StaticResourceExtension", ".Opacity = (double)(")]
    [Arguments(false, false, "StaticResourceExtension", ".Opacity = (double)(")]
    [Arguments(false, true, "StaticResourceExtension", ".Opacity = (double)(")]
    [Arguments(true, false, "DynamicResourceExtension", "global::System.Windows.Media.Brush.OpacityProperty")]
    [Arguments(false, false, "DynamicResourceExtension", "global::System.Windows.Media.Brush.OpacityProperty")]
    [Arguments(false, true, "DynamicResourceExtension", "global::System.Windows.Media.Brush.OpacityProperty")]
    public async Task ResourceObjectCompiles(bool resource, bool template, string extension, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush' ImageSource='image.bmp'>" : "<Border.Background><ImageBrush ImageSource='image.bmp'>";
        string closing = resource ? "</ImageBrush></Grid.Resources>" : "</ImageBrush></Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}<Brush.Opacity><{{extension}} ResourceKey="OpacityValue" /></Brush.Opacity>{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains(expected);
        await Assert.That(source).Contains("\"OpacityValue\"");
    }

    /// <summary>Rejects malformed or duplicate opacity resource objects.</summary>
    /// <param name="content">The invalid brush content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<Brush.Opacity><StaticResourceExtension /></Brush.Opacity>")]
    [Arguments("<Brush.Opacity><DynamicResourceExtension ResourceKey='{Unknown Key}' /></Brush.Opacity>")]
    [Arguments("<Brush.Opacity><StaticResourceExtension ResourceKey='Key' Invalid='x' /></Brush.Opacity>")]
    [Arguments("<Brush.Opacity><DynamicResourceExtension ResourceKey='Key'><Image /></DynamicResourceExtension></Brush.Opacity>")]
    [Arguments("<Brush.Opacity><StaticResourceExtension ResourceKey='A' /><DynamicResourceExtension ResourceKey='B' /></Brush.Opacity>")]
    [Arguments("<Brush.Opacity><StaticResourceExtension x:Key='Wrong' ResourceKey='Key' /></Brush.Opacity>")]
    public async Task InvalidResourceObjectIsRejected(string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Brush">{{content}}</ImageBrush></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
