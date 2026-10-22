// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical render/text attached properties can be consumed from ordinary WPF markup.</summary>
public sealed class RenderTextOptionsXamlTests
{
    /// <summary>Verifies presentation namespace resolution and inherited text settings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationMarkupLoadsRenderingAndInheritedTextOptions()
    {
        const string markup = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    RenderOptions.EdgeMode="Aliased"
                    RenderOptions.BitmapScalingMode="NearestNeighbor"
                    TextOptions.TextFormattingMode="Display"
                    TextOptions.TextRenderingMode="Grayscale"
                    TextOptions.TextHintingMode="Animated">
              <TextBlock Text="Options" />
            </Border>
            """;
        var border = (Border)XamlServices.Parse(markup);
        var child = (TextBlock)border.Child!;
        await Assert.That(RenderOptions.GetEdgeMode(border)).IsEqualTo(EdgeMode.Aliased);
        await Assert.That(RenderOptions.GetBitmapScalingMode(border)).IsEqualTo(BitmapScalingMode.NearestNeighbor);
        await Assert.That(TextOptions.GetTextFormattingMode(child)).IsEqualTo(TextFormattingMode.Display);
        await Assert.That(TextOptions.GetTextRenderingMode(child)).IsEqualTo(TextRenderingMode.Grayscale);
        await Assert.That(TextOptions.GetTextHintingMode(border)).IsEqualTo(TextHintingMode.Animated);
        await Assert.That(TextOptions.GetTextHintingMode(child)).IsEqualTo(TextHintingMode.Auto);
    }
}
