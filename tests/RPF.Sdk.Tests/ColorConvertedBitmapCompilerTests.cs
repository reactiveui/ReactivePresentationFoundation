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

    /// <summary>Reports unsupported targets and malformed syntax at the source location.</summary>
    /// <param name="markup">The source XAML.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<Button xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Content='{ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{ColorConvertedBitmap image profile' />")]
    public async Task UnsupportedMarkupHasSourceDiagnostic(string markup)
    {
        var emitter = new XamlEmitter(new("Invalid.xaml"), "Invalid.xaml");
        var exception = await Assert.That(() => emitter.Emit(XamlDocument.Parse(markup), null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Invalid.xaml(");
    }
}
