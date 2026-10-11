// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks numeric image-brush opacity property elements.</summary>
public sealed class ImageBrushLiteralOpacityCompilerTests
{
    /// <summary>The source page for compiler fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles text and Double object values alongside a nested image source.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is in a template.</param>
    /// <param name="owner">The opacity property owner.</param>
    /// <param name="value">The numeric property content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "ImageBrush", "0.5")]
    [Arguments(false, false, "ImageBrush", "0.5")]
    [Arguments(false, true, "ImageBrush", "0.5")]
    [Arguments(true, false, "Brush", "<sys:Double>0.35</sys:Double>")]
    [Arguments(false, false, "Brush", "<sys:Double>0.35</sys:Double>")]
    [Arguments(false, true, "Brush", "<sys:Double>0.35</sys:Double>")]
    public async Task NumericOpacityCompiles(bool resource, bool template, string owner, string value)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'>" : "<Border.Background><ImageBrush>";
        string closing = resource ? "</ImageBrush></Grid.Resources>" : "</ImageBrush></Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                      xmlns:sys="clr-namespace:System;assembly=mscorlib">
                {{opening}}
                    <ImageBrush.ImageSource><BitmapImage UriSource="image.bmp" /></ImageBrush.ImageSource>
                    <{{owner}}.Opacity>{{value}}</{{owner}}.Opacity>
                {{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains("new global::System.Windows.Media.Imaging.BitmapImage()");
        await Assert.That(source).Contains(".Opacity = global::System.Double.Parse(");
    }

    /// <summary>Rejects invalid or mixed brush and property content.</summary>
    /// <param name="content">The invalid brush content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<ImageBrush.Opacity>invalid</ImageBrush.Opacity>")]
    [Arguments("<ImageBrush.Opacity />")]
    [Arguments("<ImageBrush.Opacity>text<sys:Double>0.5</sys:Double></ImageBrush.Opacity>")]
    [Arguments("<ImageBrush.Opacity><sys:Double x:Key='Wrong'>0.5</sys:Double></ImageBrush.Opacity>")]
    [Arguments("unexpected<ImageBrush.Opacity>0.5</ImageBrush.Opacity>")]
    [Arguments("<ImageBrush.Opacity>0.5</ImageBrush.Opacity><Brush.Opacity>0.4</Brush.Opacity>")]
    public async Task InvalidNumericOpacityIsRejected(string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:sys="clr-namespace:System;assembly=mscorlib">
                <Grid.Resources><ImageBrush x:Key="Brush">{{content}}</ImageBrush></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
