// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks color-converted bitmap markup on object-valued headers.</summary>
public sealed class ColorBitmapHeaderCompilerTests
{
    /// <summary>Compiles direct and qualified headers in normal and template content.</summary>
    /// <param name="owner">The header control.</param>
    /// <param name="property">The header attribute.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("HeaderedContentControl", "Header")]
    [Arguments("GroupBox", "Header")]
    [Arguments("GroupBox", "GroupBox.Header")]
    [Arguments("GroupBox", "HeaderedContentControl.Header")]
    [Arguments("Expander", "Header")]
    [Arguments("TabItem", "Header")]
    [Arguments("HeaderedItemsControl", "Header")]
    [Arguments("MenuItem", "Header")]
    [Arguments("MenuItem", "HeaderedItemsControl.Header")]
    public async Task HeaderOwnersCompile(string owner, string property)
    {
        foreach (bool template in new[] { false, true })
        {
            var element = XamlDocument.Parse($$"""
                <{{owner}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                           {{property}}="{ColorConvertedBitmap image.bmp source.icc}" />
                """);
            var emitter = new XamlEmitter(new("Header.xaml"), "Views/Header.xaml", false, true, "Sample");
            _ = emitter.Emit(element, null, template);
            string source = emitter.Statements.ToString();
            await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
            await Assert.That(source).Contains("/Sample;component/Views/Header.xaml");
            await Assert.That(source).Contains(template ? $".SetTemplateValue(global::System.Windows.Controls.{owner}.HeaderProperty" : ".Header =");
        }
    }

    /// <summary>Retains resource lookup and the logical page URI for header arguments.</summary>
    /// <param name="template">Whether the header belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HeaderAcceptsResourceArgument(bool template)
    {
        var element = XamlDocument.Parse("""
            <GroupBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      Header="{ColorConvertedBitmap {StaticResource Arguments}}" />
            """);
        var emitter = new XamlEmitter(new("Header.xaml"), "Views/Header.xaml", false, true, "Sample");
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString() + emitter.DeferredStatements;
        await Assert.That(source).Contains(".FindResource(\"Arguments\")");
        await Assert.That(source).Contains("/Sample;component/Views/Header.xaml");
    }

    /// <summary>Rejects mismatched owners and repeated header assignments.</summary>
    /// <param name="markup">The invalid declaration.</param>
    /// <returns>The diagnostic assertion.</returns>
    [Test]
    [Arguments("<Button Header='{ColorConvertedBitmap a b}' />")]
    [Arguments("<GroupBox HeaderedItemsControl.Header='{ColorConvertedBitmap a b}' />")]
    [Arguments("<GroupBox Header='one' GroupBox.Header='{ColorConvertedBitmap a b}' />")]
    [Arguments("<GroupBox Header='{ColorConvertedBitmap a b}'><GroupBox.Header><TextBlock /></GroupBox.Header></GroupBox>")]
    public async Task InvalidHeaderIsRejected(string markup)
    {
        var element = XamlDocument.Parse(markup.Insert(markup.IndexOf(' '), " xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'"));
        var emitter = new XamlEmitter(new("Invalid.xaml"), "Invalid.xaml");
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
