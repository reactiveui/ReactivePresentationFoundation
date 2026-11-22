// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks static-resource object sources on compiled image brushes.</summary>
public sealed class ImageBrushStaticResourceObjectCompilerTests
{
    /// <summary>The fixture's source page.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles resource objects in keyed brushes, visuals, and templates.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the visual is in a template.</param>
    /// <param name="key">The source resource key.</param>
    /// <param name="expected">The emitted key expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "Picture", "\"Picture\"")]
    [Arguments(false, false, "Picture", "\"Picture\"")]
    [Arguments(false, true, "Picture", "\"Picture\"")]
    [Arguments(false, false, "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments(false, false, "  Picture  ", "\"  Picture  \"")]
    [Arguments(false, false, "{}{literal}", "\"{literal}\"")]
    [Arguments(false, false, "", "\"\"")]
    public async Task StaticSourceObjectCompiles(bool resource, bool template, string key, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'>" : "<Border.Background><ImageBrush>";
        string closing = resource ? "</ImageBrush></Grid.Resources>" : "</ImageBrush></Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}<ImageBrush.ImageSource><StaticResourceExtension ResourceKey="{{key}}" /></ImageBrush.ImageSource>{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string statements = resource || template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        await Assert.That(statements).Contains(".ImageSource = (global::System.Windows.Media.ImageSource)");
        await Assert.That(statements).Contains(expected);
    }

    /// <summary>Rejects malformed static resource objects.</summary>
    /// <param name="extension">The malformed source object.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<StaticResourceExtension />")]
    [Arguments("<StaticResourceExtension ResourceKey='{Unknown Key}' />")]
    [Arguments("<StaticResourceExtension ResourceKey='Key' Invalid='x' />")]
    [Arguments("<StaticResourceExtension ResourceKey='Key'><Image /></StaticResourceExtension>")]
    public async Task InvalidStaticSourceObjectIsRejected(string extension)
    {
        var element = XamlDocument.Parse($$"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush><ImageBrush.ImageSource>{{extension}}</ImageBrush.ImageSource></ImageBrush></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
