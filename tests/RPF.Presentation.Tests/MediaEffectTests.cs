// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Media.Effects;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the blur, drop shadow and pixel shader defaults and setters, the clone behaviour of the effects, and the root automation peer.</summary>
[NotInParallel]
public sealed class MediaEffectTests
{
    /// <summary>The default blur radius.</summary>
    private const double DefaultRadius = 5;

    /// <summary>The blur radius set by the checks.</summary>
    private const double ChangedRadius = 9;

    /// <summary>The default shadow direction, in degrees.</summary>
    private const double DefaultDirection = 315;

    /// <summary>The default shadow depth.</summary>
    private const double DefaultShadowDepth = 5;

    /// <summary>The compiled shader bytes used by the stream checks.</summary>
    private static readonly byte[] Bytecode = [1, 2, 3, 4];

    /// <summary>Three bytes, which are not a whole number of four byte words.</summary>
    private static readonly byte[] PartialWord = [1, 2, 3];

    /// <summary>The bytecode of a pixel shader version 2.0 that has no instructions.</summary>
    private static readonly byte[] EmptyShader = [0, 2, 0xFF, 0xFF, 0xFF, 0xFF, 0, 0];

    /// <summary>The blur effect has its defaults and accepts new values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlurEffectHasDefaultsAndAcceptsValues()
    {
        var effect = new BlurEffect();
        await Assert.That(effect.Radius).IsEqualTo(DefaultRadius);
        await Assert.That(effect.KernelType).IsEqualTo(KernelType.Gaussian);
        await Assert.That(effect.RenderingBias).IsEqualTo(RenderingBias.Performance);

        effect.Radius = ChangedRadius;
        effect.KernelType = KernelType.Gaussian;
        await Assert.That(effect.Radius).IsEqualTo(ChangedRadius);
    }

    /// <summary>A cloned blur effect keeps the values that were set on the original.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlurEffectCloneKeepsItsValues()
    {
        var effect = new BlurEffect { Radius = ChangedRadius };
        await Assert.That(effect.Clone().Radius).IsEqualTo(ChangedRadius);
        await Assert.That(effect.CloneCurrentValue().Radius).IsEqualTo(ChangedRadius);
    }

    /// <summary>The drop shadow effect has its defaults and accepts new values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropShadowEffectHasDefaultsAndAcceptsValues()
    {
        var effect = new DropShadowEffect();
        await Assert.That(effect.BlurRadius).IsEqualTo(DefaultRadius);
        await Assert.That(effect.Color).IsEqualTo(Colors.Black);
        await Assert.That(effect.Direction).IsEqualTo(DefaultDirection);
        await Assert.That(effect.Opacity).IsEqualTo(1D);
        await Assert.That(effect.ShadowDepth).IsEqualTo(DefaultShadowDepth);
        await Assert.That(effect.RenderingBias).IsEqualTo(RenderingBias.Performance);

        effect.Color = Colors.Red;
        await Assert.That(effect.Color).IsEqualTo(Colors.Red);
    }

    /// <summary>A cloned drop shadow effect keeps the colour that was set on the original.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropShadowEffectCloneKeepsItsColour()
    {
        var effect = new DropShadowEffect { Color = Colors.Red };
        await Assert.That(effect.Clone().Color).IsEqualTo(Colors.Red);
    }

    /// <summary>The pixel shader defaults to automatic rendering and no source, and loads the bytecode that a file URI names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelShaderHasDefaultsAndLoadsAFileUri()
    {
        var shader = new PixelShader();
        await Assert.That(shader.ShaderRenderMode).IsEqualTo(ShaderRenderMode.Auto);
        await Assert.That(shader.UriSource).IsNull();

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.ps");
        try
        {
            await File.WriteAllBytesAsync(path, EmptyShader);
            var uri = new Uri(path);
            shader.UriSource = uri;
            await Assert.That(shader.UriSource).IsEqualTo(uri);
            await Assert.That(shader.Clone().UriSource).IsEqualTo(uri);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A source URI that is neither a file nor a pack URI is refused, as WPF refuses it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelShaderRefusesAnHttpUri()
    {
        var shader = new PixelShader();
        await Assert.That(() => shader.UriSource = new("https://example.com/shader.ps")).Throws<ArgumentException>();
    }

    /// <summary>Reading a stream into a pixel shader consumes the whole stream, and a null stream clears the shader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelShaderReadsTheWholeStream()
    {
        var shader = new PixelShader();
        await using var stream = new MemoryStream(Bytecode);
        shader.SetStreamSource(stream);
        await Assert.That(stream.Position).IsEqualTo(Bytecode.LongLength);
        await Assert.That(() => shader.SetStreamSource(null!)).ThrowsNothing();
    }

    /// <summary>A stream that cannot seek, or whose length is not a whole number of four byte words, is refused as WPF refuses it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelShaderRefusesUnusableStreams()
    {
        var shader = new PixelShader();
        await using var shortStream = new MemoryStream(PartialWord);
        await Assert.That(() => shader.SetStreamSource(shortStream)).Throws<InvalidOperationException>();
        await using var forward = new ForwardOnlyStream(Bytecode);
        await Assert.That(() => shader.SetStreamSource(forward)).Throws<InvalidOperationException>();
    }

    /// <summary>The root automation peer reports a pane named after its owner's type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericRootPeerReportsAPaneNamedAfterItsOwner()
    {
        var peer = new GenericRootAutomationPeer(new Border());
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Pane);
        await Assert.That(peer.GetName()).IsEqualTo("Border");
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(GenericRootAutomationPeer));
    }

    /// <summary>A stream that cannot seek.</summary>
    /// <param name="bytes">The content of the stream.</param>
    private sealed class ForwardOnlyStream(byte[] bytes) : MemoryStream(bytes)
    {
        /// <inheritdoc/>
        public override bool CanSeek => false;
    }
}
