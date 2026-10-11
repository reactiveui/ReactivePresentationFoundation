// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks image-brush opacity binding property elements.</summary>
public sealed class ImageBrushOpacityBindingObjectCompilerTests
{
    /// <summary>The source page for compiler fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles a binding object and a separate image-source property element.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is in a template.</param>
    /// <param name="owner">The opacity property's owner spelling.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "ImageBrush")]
    [Arguments(false, false, "ImageBrush")]
    [Arguments(false, true, "ImageBrush")]
    [Arguments(true, false, "Brush")]
    [Arguments(false, false, "Brush")]
    [Arguments(false, true, "Brush")]
    public async Task OpacityBindingObjectCompiles(bool resource, bool template, string owner)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'>" : "<Border.Background><ImageBrush>";
        string closing = resource ? "</ImageBrush></Grid.Resources>" : "</ImageBrush></Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}
                    <ImageBrush.ImageSource><BitmapImage UriSource="image.bmp" /></ImageBrush.ImageSource>
                    <{{owner}}.Opacity><Binding Path="Amount" /></{{owner}}.Opacity>
                {{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string construction = emitter.Statements.ToString();
        string bindings = resource || template ? construction : emitter.DeferredStatements.ToString();
        await Assert.That(construction).Contains("new global::System.Windows.Media.Imaging.BitmapImage()");
        await Assert.That(bindings).Contains("global::System.Windows.Data.BindingOperations.SetBinding(");
        await Assert.That(bindings).Contains("global::System.Windows.Media.Brush.OpacityProperty");
        await Assert.That(bindings).Contains("Amount");
    }

    /// <summary>Allows a source attribute alongside an opacity property element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceAttributeAndOpacityPropertyCompileTogether()
    {
        var element = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="image.bmp">
                    <ImageBrush.Opacity><Binding Path="Amount" /></ImageBrush.Opacity>
                </ImageBrush></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("BitmapFrame.Create(");
        await Assert.That(emitter.DeferredStatements.ToString()).Contains("global::System.Windows.Media.Brush.OpacityProperty");
    }

    /// <summary>Rejects duplicate assignments and malformed opacity content.</summary>
    /// <param name="attributes">The brush's attributes.</param>
    /// <param name="content">The brush's child content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Opacity='0.5'", "<ImageBrush.Opacity><Binding Path='Amount' /></ImageBrush.Opacity>")]
    [Arguments("", "<ImageBrush.Opacity><Binding /></ImageBrush.Opacity><Brush.Opacity><Binding /></Brush.Opacity>")]
    [Arguments("ImageSource='image.bmp'", "<ImageBrush.ImageSource><BitmapImage UriSource='other.bmp' /></ImageBrush.ImageSource>")]
    [Arguments("", "<ImageBrush.Opacity><Image /></ImageBrush.Opacity>")]
    [Arguments("", "<ImageBrush.Opacity><Binding /><Binding /></ImageBrush.Opacity>")]
    [Arguments("", "<ImageBrush.Opacity><Binding x:Key='Wrong' /></ImageBrush.Opacity>")]
    public async Task InvalidPropertiesAreRejected(string attributes, string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Brush" {{attributes}}>{{content}}</ImageBrush></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
