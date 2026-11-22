// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks lexical static resource lookup for keyed image brushes.</summary>
public sealed class ImageBrushScopedResourceCompilerTests
{
    /// <summary>Tests the attribute and object forms of a keyed brush source.</summary>
    /// <param name="objectForm">Whether the resource is an extension object.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task KeyedBrushSearchesLocalThenEnclosingScope(bool objectForm)
    {
        string brush = objectForm
            ? "<ImageBrush x:Key='Brush'><ImageBrush.ImageSource><StaticResourceExtension ResourceKey='Picture' /></ImageBrush.ImageSource></ImageBrush>"
            : "<ImageBrush x:Key='Brush' ImageSource='{StaticResource Picture}' />";
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" /></Grid.Resources>
                <Grid><Grid.Resources>{{brush}}</Grid.Resources></Grid>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("Brush.xaml"), "Brush.xaml");
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        int local = source.IndexOf(".TryGetValue(\"Picture\"", StringComparison.Ordinal);
        int enclosing = source.IndexOf(".FindResource(\"Picture\")", StringComparison.Ordinal);
        await Assert.That(local).IsGreaterThan(-1);
        await Assert.That(enclosing).IsGreaterThan(local);
    }
}
