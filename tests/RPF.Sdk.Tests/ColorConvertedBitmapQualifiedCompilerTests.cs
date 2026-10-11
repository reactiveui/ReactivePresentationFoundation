// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks owner-qualified color-converted image source markup.</summary>
public sealed class ColorConvertedBitmapQualifiedCompilerTests
{
    /// <summary>The fixture's source page.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles the qualified Image.Source spelling with the same value layer as Source.</summary>
    /// <param name="template">Whether the image belongs to a template.</param>
    /// <param name="argument">The literal or resource-supplied conversion argument.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "image.bmp source.icc")]
    [Arguments(true, "image.bmp source.icc")]
    [Arguments(false, "{StaticResource ProfileArguments}")]
    [Arguments(true, "{StaticResource ProfileArguments}")]
    public async Task OwnerQualifiedImageSourceCompiles(bool template, string argument)
    {
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Image.Source="{ColorConvertedBitmap {{argument}}}" />
            """);
        var emitter = new XamlEmitter(new(Page), "Views/Brush.xaml", false, true, "Sample");
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
        await Assert.That(source).Contains(template ? ".SetTemplateValue(global::System.Windows.Controls.Image.SourceProperty" : ".Source =");
        await Assert.That(source).Contains("/Sample;component/Views/Brush.xaml");
    }

    /// <summary>Rejects a converted source assigned using both attribute spellings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerQualifiedImageSourceRejectsDuplicateAttribute()
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="first.bmp" Image.Source="{ColorConvertedBitmap second.bmp source.icc}" />
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Rejects the non-attached Image.Source property on an unrelated owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerQualifiedImageSourceRejectsUnrelatedOwner()
    {
        var element = XamlDocument.Parse("""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    Image.Source="{ColorConvertedBitmap image.bmp source.icc}" />
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
