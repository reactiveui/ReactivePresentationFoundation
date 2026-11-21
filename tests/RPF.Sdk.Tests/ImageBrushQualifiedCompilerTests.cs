// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks owner-qualified image brush source markup.</summary>
public sealed class ImageBrushQualifiedCompilerTests
{
    /// <summary>The fixture's source page.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles supported qualified sources in resources, visuals, and templates.</summary>
    /// <param name="resource">Whether the brush is a resource.</param>
    /// <param name="template">Whether the brush is inside a template.</param>
    /// <param name="value">The source attribute value.</param>
    /// <param name="expected">The expected generated expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "image.bmp", "BitmapFrame.Create(")]
    [Arguments(false, false, "image.bmp", "BitmapFrame.Create(")]
    [Arguments(false, true, "image.bmp", "BitmapFrame.Create(")]
    [Arguments(true, false, "{StaticResource Picture}", ".ImageSource = (global::System.Windows.Media.ImageSource)")]
    [Arguments(false, false, "{StaticResource Picture}", ".ImageSource = (global::System.Windows.Media.ImageSource)")]
    [Arguments(false, true, "{StaticResource Picture}", ".ImageSource = (global::System.Windows.Media.ImageSource)")]
    [Arguments(true, false, "{Binding Picture}", "BindingOperations.SetBinding(")]
    [Arguments(false, false, "{Binding Picture}", "BindingOperations.SetBinding(")]
    [Arguments(false, true, "{Binding Picture}", "BindingOperations.SetBinding(")]
    [Arguments(true, false, "{ColorConvertedBitmap image.bmp source.icc}", "new global::System.Windows.ColorConvertedBitmapExtension(")]
    [Arguments(false, false, "{ColorConvertedBitmap image.bmp source.icc}", "new global::System.Windows.ColorConvertedBitmapExtension(")]
    [Arguments(false, true, "{ColorConvertedBitmap image.bmp source.icc}", "new global::System.Windows.ColorConvertedBitmapExtension(")]
    [Arguments(true, false, "{ColorConvertedBitmap {StaticResource ProfileArguments}}", "new global::System.Windows.ColorConvertedBitmapExtension(")]
    [Arguments(false, false, "{ColorConvertedBitmap {StaticResource ProfileArguments}}", "new global::System.Windows.ColorConvertedBitmapExtension(")]
    [Arguments(false, true, "{ColorConvertedBitmap {StaticResource ProfileArguments}}", "new global::System.Windows.ColorConvertedBitmapExtension(")]
    public async Task QualifiedSourceCompiles(bool resource, bool template, string value, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'" : "<Border.Background><ImageBrush";
        string closing = resource ? "</Grid.Resources>" : "</Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}} ImageBrush.ImageSource="{{value}}" />{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), "Views/Brush.xaml", false, true, "Sample");
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains(expected);
    }

    /// <summary>Rejects multiple assignments to the same brush source.</summary>
    /// <param name="extra">The duplicate attribute or property element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ImageSource='other.bmp' />")]
    [Arguments("><ImageBrush.ImageSource><BitmapImage UriSource='other.bmp' /></ImageBrush.ImageSource></ImageBrush>")]
    public async Task QualifiedSourceRejectsDuplicate(string extra)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Brush" ImageBrush.ImageSource="image.bmp" {{extra}}</Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
