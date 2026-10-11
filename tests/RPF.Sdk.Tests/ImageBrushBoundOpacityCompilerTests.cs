// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks compiled image-brush opacity bindings.</summary>
public sealed class ImageBrushBoundOpacityCompilerTests
{
    /// <summary>The source page for compiler fixtures.</summary>
    private const string Page = "Brush.xaml";

    /// <summary>Compiles binding markup with the appropriate initialization timing.</summary>
    /// <param name="resource">Whether the brush is keyed.</param>
    /// <param name="template">Whether the brush is in a template.</param>
    /// <param name="binding">The binding markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, "{Binding Amount}")]
    [Arguments(false, false, "{Binding Amount}")]
    [Arguments(false, true, "{Binding Amount}")]
    [Arguments(false, false, "{Binding Path=Amount, Mode=OneWay}")]
    public async Task OpacityBindingCompiles(bool resource, bool template, string binding)
    {
        string root = resource ? "Grid" : "Border";
        string opening = resource ? "<Grid.Resources><ImageBrush x:Key='Brush'" : "<Border.Background><ImageBrush";
        string closing = resource ? "</Grid.Resources>" : "</Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}} ImageSource="image.bmp" Opacity="{{binding}}" />{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, template);
        string source = resource || template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        await Assert.That(source).Contains("global::System.Windows.Data.BindingOperations.SetBinding(");
        await Assert.That(source).Contains("global::System.Windows.Media.Brush.OpacityProperty");
        await Assert.That(source).Contains("Amount");
    }

    /// <summary>Rejects unsupported binding options instead of silently discarding them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidBindingIsRejected()
    {
        var element = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="image.bmp" Opacity="{Binding Amount, UnknownOption=1}" /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
