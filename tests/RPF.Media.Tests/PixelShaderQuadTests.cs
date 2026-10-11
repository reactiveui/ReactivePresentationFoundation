// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Shaders;

namespace RPF.Media.Tests;

/// <summary>Checks derivatives, predication and the explicit level of detail instructions of the shader machine.</summary>
public sealed class PixelShaderQuadTests
{
    /// <summary>The permitted difference in a byte channel from rounding.</summary>
    private const int Tolerance = 1;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int Pixel = ShaderSampler.BytesPerPixel;

    /// <summary>The offset of the red channel in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The factor that converts a float channel to a byte.</summary>
    private const float ChannelScale = 255F;

    /// <summary>The width of the texture the level of detail tests read.</summary>
    private const int TextureSide = 4;

    /// <summary>The width of the surface that is large enough to run in parallel.</summary>
    private const int LargeWidth = 256;

    /// <summary>The height of the surface that is large enough to run in parallel.</summary>
    private const int LargeHeight = 129;

    /// <summary>The header of a shader that declares the coordinate and defines an opaque alpha.</summary>
    private const string Header = "ps_3_0\ndcl_texcoord v0\ndef c30, 0, 0, 0, 1\n";

    /// <summary>The instructions that write r0 to the colour output with an alpha of one.</summary>
    private const string Output = "mov oC0.xyz, r0\nmov oC0.w, c30.w";

    /// <summary>The header of a shader that samples the level of detail texture.</summary>
    private const string SamplerHeader = "ps_3_0\ndcl_2d s0\ndef c0, 0.125, 0.125, 0, 0\n";

    /// <summary>The width of the surfaces of the predicate tests, and the index of their last pixel plus one.</summary>
    private const int NarrowWidth = 4;

    /// <summary>The index of the last pixel of the narrow surface.</summary>
    private const int LastNarrowPixel = NarrowWidth - 1;

    /// <summary>The factor the large surface test multiplies the derivative by.</summary>
    private const float DerivativeScale = 64F;

    /// <summary>A quarter.</summary>
    private const float Quarter = 0.25F;

    /// <summary>The colour the box filter gives a pair of one black and one white texel.</summary>
    private const float Gray = 0.502F;

    /// <summary>The coordinate difference of one pixel step shows up as the derivative of the coordinate.</summary>
    /// <param name="derivative">The derivative instruction.</param>
    /// <param name="width">The width of the surface.</param>
    /// <param name="height">The height of the surface.</param>
    /// <param name="index">The pixel that is checked.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("dsx", 4, 4, 5, 0.25F, 0F)]
    [Arguments("dsy", 4, 4, 5, 0F, 0.25F)]
    [Arguments("dsx", 3, 3, 4, 0.33333F, 0F)]
    [Arguments("dsy", 3, 3, 8, 0F, 0.33333F)]
    [Arguments("dsx", 5, 7, 34, 0.2F, 0F)]
    [Arguments("dsy", 5, 7, 34, 0F, 0.142857F)]
    public async Task DerivativesDifferTheNeighboursOfAQuad(string derivative, int width, int height, int index, float red, float green)
    {
        var output = RunShader($"{Header}{derivative} r0, v0\n{Output}", width, height);
        await AssertPixel(output, index, red, green, 0F, 1F);
    }

    /// <summary>Chunks of a large surface run whole quads, so every pixel gets the derivative.</summary>
    /// <param name="column">The column of the pixel that is checked.</param>
    /// <param name="row">The row of the pixel that is checked.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(LargeWidth - 1, LargeHeight - 1)]
    [Arguments(LargeWidth / 2, LargeHeight / 2)]
    [Arguments(1, LargeHeight - 2)]
    public async Task LargeSurfacesDifferWholeQuads(int column, int row)
    {
        var output = RunShader($"{Header}def c0, 64, 64, 0, 0\ndsx r0, v0\nmul r0, r0, c0\n{Output}", LargeWidth, LargeHeight);
        await AssertPixel(output, (row * LargeWidth) + column, DerivativeScale / LargeWidth, 0F, 0F, 1F);
    }

    /// <summary>The predicate register holds the result of setp and decides which instructions write.</summary>
    /// <param name="predicate">The predicate operand of the instruction that is guarded.</param>
    /// <param name="index">The pixel that is checked.</param>
    /// <param name="red">The expected red.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("(p0.x)", 0, 0F)]
    [Arguments("(p0.x)", 3, 1F)]
    [Arguments("(!p0.x)", 0, 1F)]
    [Arguments("(!p0.x)", 3, 0F)]
    public async Task PredicatedInstructionsWriteWhereThePredicateHolds(string predicate, int index, float red)
    {
        var shader = $"{Header}def c0, 0.5, 0, 0, 0\ndef c1, 1, 0, 0, 0\nsetp_gt p0.x, v0.x, c0.x\n{predicate} mov r0, c1\n{Output}";
        var output = RunShader(shader, NarrowWidth, 1);
        await AssertPixel(output, index, red, 0F, 0F, 1F);
    }

    /// <summary>A predicated write keeps the components its mask leaves out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PredicatedWritesKeepMaskedComponents()
    {
        const string Shader = $"{Header}def c0, 0.5, 0, 0, 0\ndef c1, 1, 1, 1, 1\ndef c2, 0, 0.25, 0, 0\nmov r0, c2\nsetp_gt p0.x, v0.x, c0.x\n(p0.x) mov r0.x, c1\n{Output}";
        var output = RunShader(Shader, NarrowWidth, 1);
        await AssertPixel(output, 0, 0F, Quarter, 0F, 1F);
        await AssertPixel(output, LastNarrowPixel, 1F, Quarter, 0F, 1F);
    }

    /// <summary>A break on the predicate leaves a loop when the predicate holds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreakOnThePredicateLeavesTheLoop()
    {
        const string Shader = $"{Header}def c0, 0.125, 0, 0, 0\ndef c1, 0.25, 0, 0, 0\ndefi i0, 8, 0, 0, 0\nrep i0\nadd r0, r0, c0\nsetp_ge p0.x, r0.x, c1.x\nbreakp p0.x\nendrep\n{Output}";
        var output = RunShader(Shader, 1, 1);
        await AssertPixel(output, 0, Quarter, 0F, 0F, 1F);
    }

    /// <summary>The load with an explicit level reads the level the fourth coordinate names.</summary>
    /// <param name="level">The level in the fourth component of the coordinate.</param>
    /// <param name="expected">The expected value of every colour channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0F, 0F)]
    [Arguments(1F, Gray)]
    [Arguments(2F, Gray)]
    [Arguments(9F, Gray)]
    public async Task ExplicitLevelSelectsTheMipLevel(float level, float expected)
    {
        var shader = string.Create(CultureInfo.InvariantCulture, $"{SamplerHeader}def c1, 0.125, 0.125, 0, {level}\ntexldl r0, c1, s0\nmov oC0, r0");
        var output = RunShader(shader, 1, 1, CreateStripes(), TextureSide);
        await AssertPixel(output, 0, expected, expected, expected, 1F);
    }

    /// <summary>The load with a bias adds it to the level the size of the surface selects.</summary>
    /// <param name="bias">The bias in the fourth component of the coordinate.</param>
    /// <param name="expected">The expected value of every colour channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0F, Gray)]
    [Arguments(-2F, 0F)]
    public async Task BiasedLoadAddsToTheDerivedLevel(float bias, float expected)
    {
        var shader = string.Create(CultureInfo.InvariantCulture, $"{SamplerHeader}def c1, 0.125, 0.125, 0, {bias}\ntexldb r0, c1, s0\nmov oC0, r0");
        var output = RunShader(shader, 1, 1, CreateStripes(), TextureSide);
        await AssertPixel(output, 0, expected, expected, expected, 1F);
    }

    /// <summary>The load with gradients picks the level from the footprint of the gradients.</summary>
    /// <param name="gradient">The change of the horizontal coordinate for one pixel step.</param>
    /// <param name="expected">The expected value of every colour channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0F, 0F)]
    [Arguments(0.25F, 0F)]
    [Arguments(1F, Gray)]
    public async Task GradientLoadSelectsTheLevelFromTheFootprint(float gradient, float expected)
    {
        var shader = string.Create(CultureInfo.InvariantCulture, $"{SamplerHeader}def c1, {gradient}, 0, 0, 0\ndef c2, 0, {gradient}, 0, 0\ntexldd r0, c0, s0, c1, c2\nmov oC0, r0");
        var output = RunShader(shader, 1, 1, CreateStripes(), TextureSide);
        await AssertPixel(output, 0, expected, expected, expected, 1F);
    }

    /// <summary>Creates a texture whose columns alternate between opaque black and opaque white.</summary>
    /// <returns>The pixels in blue, green, red, alpha order.</returns>
    private static byte[] CreateStripes()
    {
        var pixels = new byte[TextureSide * TextureSide * Pixel];
        for (var i = 0; i < TextureSide * TextureSide; i++)
        {
            var white = (i & 1) == 1;
            var value = white ? byte.MaxValue : (byte)0;
            pixels[i * Pixel] = value;
            pixels[(i * Pixel) + 1] = value;
            pixels[(i * Pixel) + RedOffset] = value;
            pixels[(i * Pixel) + Pixel - 1] = byte.MaxValue;
        }

        return pixels;
    }

    /// <summary>Assembles and runs a shader.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="width">The width of the surface.</param>
    /// <param name="height">The height of the surface.</param>
    /// <param name="texture">The pixels of the texture at sampler zero, or null.</param>
    /// <param name="textureWidth">The width of the texture.</param>
    /// <returns>The output pixels.</returns>
    private static byte[] RunShader(string assembly, int width, int height, byte[]? texture = null, int textureWidth = 1)
    {
        var executor = new PixelShaderExecutor(ShaderBytecodeReader.Parse(ShaderAssembler.Assemble(assembly)));
        var samplers = new ShaderSampler[ShaderRegisterFile.SamplerCount];
        samplers[0] = new(texture, textureWidth, texture is null ? 1 : texture.Length / Pixel / textureWidth, false);
        var output = new byte[width * height * Pixel];
        ShaderConstants constants = new();
        executor.Execute(constants, samplers, width, height, output);
        return output;
    }

    /// <summary>Checks one output pixel against expected float channels.</summary>
    /// <param name="pixels">The output pixels in blue, green, red, alpha order.</param>
    /// <param name="index">The index of the pixel.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <param name="blue">The expected blue.</param>
    /// <param name="alpha">The expected alpha.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPixel(byte[] pixels, int index, float red, float green, float blue, float alpha)
    {
        var offset = index * Pixel;
        await Assert.That(Difference(pixels[offset + RedOffset], red)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Difference(pixels[offset + 1], green)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Difference(pixels[offset], blue)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Difference(pixels[offset + Pixel - 1], alpha)).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>Measures how far a byte channel is from an expected float channel.</summary>
    /// <param name="actual">The byte.</param>
    /// <param name="expected">The expected value from zero through one.</param>
    /// <returns>The distance in byte steps.</returns>
    private static int Difference(byte actual, float expected) => Math.Abs(actual - (int)MathF.Round(Math.Clamp(expected, 0F, 1F) * ChannelScale));
}
