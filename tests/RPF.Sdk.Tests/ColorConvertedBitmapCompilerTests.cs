// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks compiled color-converted image markup and its page URI context.</summary>
public sealed class ColorConvertedBitmapCompilerTests
{
    /// <summary>Uses the logical page and component assembly for relative profile resources.</summary>
    /// <param name="template">Whether to emit a template value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImageSourceRetainsMarkupAndPageIdentity(bool template)
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{ColorConvertedBitmap ../image.bmp ../source.icc ../destination.icc}" />
            """);
        var emitter = new XamlEmitter(new("Physical.xaml"), "Linked Views/Page.xaml", false, true, "Sample.Assembly");
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains("/Sample.Assembly;component/Linked Views/Page.xaml");
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(\"../image.bmp ../source.icc ../destination.icc\")");
        await Assert.That(source).Contains("typeof(global::System.Windows.Markup.IUriContext)");
        await Assert.That(source).Contains(template ? ".SetTemplateValue(global::System.Windows.Controls.Image.SourceProperty" : ".Source =");
    }

    /// <summary>Resolves the short and full extension names in the presentation namespace.</summary>
    /// <param name="name">The extension token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ColorConvertedBitmap")]
    [Arguments("ColorConvertedBitmapExtension")]
    [Arguments("p:ColorConvertedBitmap")]
    [Arguments("p:ColorConvertedBitmapExtension")]
    public async Task PresentationNamespaceAliasesCompile(string name)
    {
        string markup = $"{{{name} image.bmp source.icc}}";
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:p="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new("Alias.xaml"), "Alias.xaml");
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"image.bmp source.icc\")");
    }

    /// <summary>Resolves the extension through its WPF CLR namespace and assembly.</summary>
    /// <param name="name">The extension token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("w:ColorConvertedBitmap")]
    [Arguments("w:ColorConvertedBitmapExtension")]
    public async Task PresentationFrameworkClrNamespaceCompiles(string name)
    {
        string markup = $"{{{name} image.bmp source.icc}}";
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:w="clr-namespace:System.Windows;assembly=PresentationFramework"
                   Source="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new("ClrAlias.xaml"), "ClrAlias.xaml");
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"image.bmp source.icc\")");
    }

    /// <summary>Preserves the empty argument for the extension's normal missing-image diagnostic.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyMarkupUsesTheExtensionDiagnostic()
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Source="{ColorConvertedBitmap}" />
            """);
        var emitter = new XamlEmitter(new("Empty.xaml"), "Empty.xaml");
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"\")");
    }

    /// <summary>Reports unsupported targets and malformed syntax at the source location.</summary>
    /// <param name="markup">The source XAML.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<Button xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Content='{ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{ColorConvertedBitmap image profile' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{missing:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:p='urn:other' Source='{p:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:w='clr-namespace:System.Windows;assembly=Other' Source='{w:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:w='clr-namespace:X;assembly=PresentationFramework' Source='{w:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{ColorConvertedBitmap}}' />")]
    public async Task UnsupportedMarkupHasSourceDiagnostic(string markup)
    {
        var emitter = new XamlEmitter(new("Invalid.xaml"), "Invalid.xaml");
        var exception = await Assert.That(() => emitter.Emit(XamlDocument.Parse(markup), null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Invalid.xaml(");
    }
}
