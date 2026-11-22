// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks dynamic resources on compiled image brushes.</summary>
public sealed class ImageBrushDynamicResourceCompilerTests
{
    /// <summary>The fixture's source page.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles both source spellings in keyed, inline and template brushes.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is inside a template.</param>
    /// <param name="property">The source attribute spelling.</param>
    /// <param name="key">The resource key markup.</param>
    /// <param name="expected">The generated resource key.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "ImageSource", "Picture", "\"Picture\"")]
    [Arguments(false, false, "ImageSource", "Picture", "\"Picture\"")]
    [Arguments(false, true, "ImageSource", "Picture", "\"Picture\"")]
    [Arguments(true, false, "ImageBrush.ImageSource", "ResourceKey=Picture", "\"Picture\"")]
    [Arguments(false, false, "ImageBrush.ImageSource", "Picture", "\"Picture\"")]
    [Arguments(false, true, "ImageBrush.ImageSource", "Picture", "\"Picture\"")]
    [Arguments(false, false, "ImageSource", "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    public async Task DynamicSourceCompiles(bool resource, bool template, string property, string key, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'" : "<Border.Background><ImageBrush";
        string closing = resource ? "</Grid.Resources>" : "</Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}} {{property}}="{DynamicResource {{key}}}" />{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains("global::System.Windows.Media.ImageBrush.ImageSourceProperty");
        await Assert.That(source).Contains($"new global::System.Windows.DynamicResourceExtension({expected}).ProvideValue(null!)");
    }

    /// <summary>Rejects malformed dynamic-resource keys.</summary>
    /// <param name="value">The invalid markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{DynamicResource }")]
    [Arguments("{DynamicResource Picture")]
    [Arguments("{DynamicResource {Unknown Picture}}")]
    public async Task InvalidDynamicSourceIsRejected(string value)
    {
        var element = XamlDocument.Parse($$"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="{{value}}" /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Compiles a dynamic resource extension object in an image brush source.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is inside a template.</param>
    /// <param name="key">The resource key.</param>
    /// <param name="expected">The generated key expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "Picture", "\"Picture\"")]
    [Arguments(false, false, "Picture", "\"Picture\"")]
    [Arguments(false, true, "Picture", "\"Picture\"")]
    [Arguments(false, false, "{x:Type Button}", "typeof(global::System.Windows.Controls.Button)")]
    [Arguments(false, false, "", "\"\"")]
    [Arguments(false, false, "  Picture  ", "\"  Picture  \"")]
    [Arguments(false, false, "{}{literal}", "\"{literal}\"")]
    public async Task DynamicSourceObjectCompiles(bool resource, bool template, string key, string expected)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'>" : "<Border.Background><ImageBrush>";
        string closing = resource ? "</ImageBrush></Grid.Resources>" : "</ImageBrush></Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}<ImageBrush.ImageSource><DynamicResourceExtension ResourceKey="{{key}}" /></ImageBrush.ImageSource>{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = $"{emitter.Statements}{emitter.DeferredStatements}";
        await Assert.That(source).Contains("global::System.Windows.Media.ImageBrush.ImageSourceProperty");
        await Assert.That(source).Contains($"new global::System.Windows.DynamicResourceExtension({expected}).ProvideValue(null!)");
    }

    /// <summary>Rejects malformed dynamic resource extension objects.</summary>
    /// <param name="extension">The invalid object markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<DynamicResourceExtension />")]
    [Arguments("<DynamicResourceExtension ResourceKey='{Unknown Key}' />")]
    [Arguments("<DynamicResourceExtension ResourceKey='Key' Invalid='x' />")]
    [Arguments("<DynamicResourceExtension ResourceKey='Key'><Image /></DynamicResourceExtension>")]
    public async Task InvalidDynamicSourceObjectIsRejected(string extension)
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
