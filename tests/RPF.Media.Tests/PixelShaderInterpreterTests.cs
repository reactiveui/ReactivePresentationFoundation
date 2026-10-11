// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Shaders;

namespace RPF.Media.Tests;

/// <summary>Checks that the shader machine runs the pixel shader instructions as Direct3D defines them.</summary>
public sealed class PixelShaderInterpreterTests
{
    /// <summary>The permitted difference in a byte channel from rounding.</summary>
    private const int Tolerance = 1;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int Pixel = ShaderSampler.BytesPerPixel;

    /// <summary>The offset of the red channel in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The number two.</summary>
    private const int Two = 2;

    /// <summary>The number four.</summary>
    private const int Four = 4;

    /// <summary>One half.</summary>
    private const float Half = 0.5F;

    /// <summary>One quarter.</summary>
    private const float Quarter = 0.25F;

    /// <summary>Three quarters.</summary>
    private const float ThreeQuarters = 0.75F;

    /// <summary>The factor that converts a float channel to a byte.</summary>
    private const float ChannelScale = 255F;

    /// <summary>A shader prelude that defines an opaque black constant and leaves the colour output to the test.</summary>
    private const string Prelude = "def c30, 0, 0, 0, 1\n";

    /// <summary>The header of a shader model three shader that defines the opaque black constant the output uses.</summary>
    private const string Header = "ps_3_0\ndef c30, 0, 0, 0, 1\n";

    /// <summary>The instructions that write the first three components of r0 and an alpha of one to the colour output.</summary>
    private const string Output = "mov oC0.xyz, r0\nmov oC0.w, c30.w";

    /// <summary>The width of the surface that is large enough to run in parallel.</summary>
    private const int LargeWidth = 256;

    /// <summary>The height of the surface that is large enough to run in parallel.</summary>
    private const int LargeHeight = 128;

    /// <summary>An opaque red pixel in blue, green, red, alpha order.</summary>
    private static readonly byte[] Red = [0, 0, 255, 255];

    /// <summary>An opaque green pixel in blue, green, red, alpha order.</summary>
    private static readonly byte[] Green = [0, 255, 0, 255];

    /// <summary>An opaque blue pixel in blue, green, red, alpha order.</summary>
    private static readonly byte[] Blue = [255, 0, 0, 255];

    /// <summary>Instructions on one pixel give the results Direct3D documents for them.</summary>
    /// <param name="body">The shader after the prelude, writing the colour output.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <param name="blue">The expected blue.</param>
    /// <param name="alpha">The expected alpha.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\nmov oC0, c0", 0.25F, 0.5F, 0.75F, 1F)]
    [Arguments("def c0, 0.25, 0.25, 0.25, 0.5\ndef c1, 0.25, 0.5, 0.5, 0.5\nadd oC0, c0, c1", 0.5F, 0.75F, 0.75F, 1F)]
    [Arguments("def c0, 0.75, 0.5, 0.25, 1\ndef c1, 0.25, 0.25, 0.25, 0\nsub oC0, c0, c1", 0.5F, 0.25F, 0F, 1F)]
    [Arguments("def c0, 0.5, 0.5, 1, 1\ndef c1, 0.5, 1, 0.25, 1\nmul oC0, c0, c1", 0.25F, 0.5F, 0.25F, 1F)]
    [Arguments("def c0, 0.5, 0.5, 0.5, 1\ndef c1, 0.5, 1, 0, 1\ndef c2, 0.25, 0, 0.5, 0\nmad oC0, c0, c1, c2", 0.5F, 0.5F, 0.5F, 1F)]
    [Arguments("def c0, 0.25, 0.75, 0.5, 1\ndef c1, 0.5, 0.5, 0.5, 1\nmin oC0, c0, c1", 0.25F, 0.5F, 0.5F, 1F)]
    [Arguments("def c0, 0.25, 0.75, 0.5, 1\ndef c1, 0.5, 0.5, 0.5, 1\nmax oC0, c0, c1", 0.5F, 0.75F, 0.5F, 1F)]
    [Arguments("def c0, -0.25, 0.5, -0.75, 1\nabs oC0, c0", 0.25F, 0.5F, 0.75F, 1F)]
    [Arguments("def c0, 1.25, 2.5, -0.75, 1\nfrc r0, c0\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.25F, 0.5F, 0.25F, 1F)]
    [Arguments("def c0, 4, 2, 0.5, 1\nrcp r0, c0.x\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.25F, 0.25F, 0.25F, 1F)]
    [Arguments("def c0, 16, 2, 0.5, 1\nrsq r0, c0.x\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.25F, 0.25F, 0.25F, 1F)]
    [Arguments("def c0, 0.5, 0.5, 0.5, 0\ndef c1, 1, 0.5, 0.25, 0\ndp3 r0, c0, c1\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.875F, 0.875F, 0.875F, 1F)]
    [Arguments("def c0, 0.25, 0.25, 0.25, 0.25\ndef c1, 0.5, 0.5, 0.5, 0.5\ndp4 r0, c0, c1\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.5F, 0.5F, 0.5F, 1F)]
    [Arguments("def c0, 0.25, 0.75, 0.5, 0\ndef c1, 0.5, 0.5, 0.5, 1\nslt oC0, c0, c1", 1F, 0F, 0F, 1F)]
    [Arguments("def c0, 0.25, 0.75, 0.5, 1\ndef c1, 0.5, 0.5, 0.5, 1\nsge oC0, c0, c1", 0F, 1F, 1F, 1F)]
    [Arguments("def c0, -1, 2, 2, 2\nexp r0, c0.x\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.5F, 0.5F, 0.5F, 1F)]
    [Arguments("def c0, 1.5, 2, 2, 2\nlog r0, c0.x\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.585F, 0.585F, 0.585F, 1F)]
    [Arguments("def c0, -0.5, 2, 2, 2\npow r0, c0.x, c0.y\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.25F, 0.25F, 0.25F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 1, 1\ndef c1, 1, 1, 0.5, 1\ndef c2, 0, 0, 0, 0.5\nlrp oC0, c0, c1, c2", 0.25F, 0.5F, 0.5F, 1F)]
    [Arguments("def c0, -1, 1, 0, -1\ndef c1, 0.25, 0.5, 0.75, 1\ndef c2, 0.75, 0.5, 0.25, 1\ncmp oC0, c0, c1, c2", 0.75F, 0.5F, 0.75F, 1F)]
    [Arguments("def c0, 0.25, 0.75, 0.5, 0.9\ndef c1, 1, 1, 1, 1\ndef c2, 0, 0.5, 0.25, 0\ncnd oC0, c0, c1, c2", 0F, 1F, 0.25F, 1F)]
    [Arguments("def c0, 0.5, 0, 0, 0\ndef c1, 0, 0.5, 0, 0\ncrs r0.xyz, c0, c1\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0F, 0F, 0.25F, 1F)]
    [Arguments("def c0, 3, 0, 4, 0\nnrm r0, c0\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.6F, 0F, 0.8F, 1F)]
    [Arguments("def c0, 0.5, 0.5, 0, 2\nlit r0, c0\nmov oC0, r0", 1F, 0.5F, 0.25F, 1F)]
    [Arguments("def c0, 0, 0.5, 0.25, 0\ndef c1, 0, 0.5, 0, 1\ndst oC0, c0, c1", 1F, 0.25F, 0.25F, 1F)]
    [Arguments("def c0, 0.5235988, 0, 0, 0\ndef c1, 0, 0, 0, 0\ndef c2, 0, 0, 0, 0\nsincos r0.xy, c0.x, c1, c2\nmov oC0, c30\nmov oC0.xy, r0", 0.866F, 0.5F, 0F, 1F)]
    [Arguments("def c0, 0.5, 0.5, 0, 0\ndef c1, 0.5, 1, 0, 0\ndef c2, 0.125, 0, 0, 0\ndp2add r0, c0, c1, c2.x\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.875F, 0.875F, 0.875F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\ndef c1, 0, 1, 0, 0\ndef c2, 1, 0, 0, 0\ndef c3, 0, 0, 1, 0\nm3x3 r0.xyz, c0, c1\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 0.5F, 0.25F, 0.75F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\ndef c1, 0, 0, 0, 1\ndef c2, 0, 0, 1, 0\ndef c3, 0, 1, 0, 0\ndef c4, 0, 0, 0, 1\nm4x4 r0, c0, c1\nmov oC0, r0", 1F, 0.75F, 0.5F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\ndef c1, 0, 0, 0, 1\ndef c2, 0, 0, 1, 0\ndef c3, 0, 1, 0, 0\nm4x3 r0.xyz, c0, c1\nmov oC0.xyz, r0\nmov oC0.w, c30.w", 1F, 0.75F, 0.5F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\ndef c1, 1, 0, 0, 0\ndef c2, 0, 1, 0, 0\ndef c3, 0, 0, 1, 0\ndef c4, 1, 1, 1, 0\nm3x4 r0, c0, c1\nmov oC0, r0", 0.25F, 0.5F, 0.75F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\ndef c1, 0, 1, 0, 0\ndef c2, 1, 0, 0, 0\nm3x2 r0.xy, c0, c1\nmov oC0, c30\nmov oC0.xy, r0", 0.5F, 0.25F, 0F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 0\nmov oC0, 1-c0", 0.75F, 0.5F, 0.25F, 1F)]
    [Arguments("def c0, 2, -1, 0.5, 3\nmov_sat oC0, c0", 1F, 0F, 0.5F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.125, 0.5\nmov_x2 oC0, c0", 0.5F, 1F, 0.25F, 1F)]
    [Arguments("def c0, 0.5, 1, 0.25, 2\nmov_d2 oC0, c0", 0.25F, 0.5F, 0.125F, 1F)]
    [Arguments("def c0, 0.75, 1, 0.5, 1.5\nmov oC0, c0_bias", 0.25F, 0.5F, 0F, 1F)]
    [Arguments("def c0, 0.75, 0.5, 1, 1\nmov oC0, c0_bx2", 0.5F, 0F, 1F, 1F)]
    [Arguments("def c0, -0.25, 0.5, -0.75, -1\nmov oC0, -c0", 0.25F, 0F, 0.75F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 1\nmov r0, c0.zyxw\nmov oC0, r0", 0.75F, 0.5F, 0.25F, 1F)]
    [Arguments("def c0, 0.25, 0.5, 0.75, 0.9\nmov oC0, c30\nmov oC0.yz, c0", 0F, 0.5F, 0.75F, 1F)]
    [Arguments("def c0, 1, 1, 1, 0.5\nmov oC0, c0", 0.5F, 0.5F, 0.5F, 0.5F)]
    [Arguments("def c0, -2, 3, 0.5, 1\nmov oC0, c0", 0F, 1F, 0.5F, 1F)]
    [Arguments("mov oC0, c0", 0F, 0F, 0F, 0F)]
    public async Task InstructionsGiveTheDocumentedResults(string body, float red, float green, float blue, float alpha)
    {
        var output = RunShader($"{Prelude}{body}", 1, 1);
        await AssertPixel(output, 0, red, green, blue, alpha);
    }

    /// <summary>A shader of model 3.0 runs loops, branches, calls and the pixel position.</summary>
    /// <param name="shader">The whole shader.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <param name="blue">The expected blue.</param>
    /// <param name="alpha">The expected alpha.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments($"{Header}def c0, 0.125, 0, 0, 0\ndefi i0, 4, 0, 0, 0\nrep i0\nadd r0, r0, c0\nendrep\n{Output}", 0.5F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.125, 0, 0, 0\ndef c1, 0.25, 0, 0, 0\ndef c2, 0.0625, 0, 0, 0\ndefi i0, 3, 0, 1, 0\nloop aL, i0\nadd r0, r0, c[aL]\nendloop\n{Output}", 0.4375F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c1, 0.125, 0, 0, 0\ndef c2, 0.25, 0, 0, 0\ndef c3, 0.0625, 0, 0, 0\ndefi i0, 2, 1, 2, 0\nloop aL, i0\nadd r0, r0, c[aL]\nendloop\n{Output}", 0.1875F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.25, 0.5, 0.75, 1\ndef c1, 0.75, 0.5, 0.25, 1\ndefb b0, true\nif b0\nmov oC0, c0\nelse\nmov oC0, c1\nendif", 0.25F, 0.5F, 0.75F, 1F)]
    [Arguments("ps_3_0\ndef c0, 0.25, 0.5, 0.75, 1\ndef c1, 0.75, 0.5, 0.25, 1\ndefb b0, false\nif b0\nmov oC0, c0\nelse\nmov oC0, c1\nendif", 0.75F, 0.5F, 0.25F, 1F)]
    [Arguments("ps_3_0\ndef c0, 0.25, 0.5, 0.75, 1\ndef c1, 0.75, 0.5, 0.25, 1\nmov oC0, c1\nif_gt c0.x, c1.x\nmov oC0, c0\nendif", 0.75F, 0.5F, 0.25F, 1F)]
    [Arguments("ps_3_0\ndef c0, 0.25, 0.5, 0.75, 1\ndef c1, 0.75, 0.5, 0.25, 1\nmov oC0, c1\nif_lt c0.x, c1.x\nmov oC0, c0\nendif", 0.25F, 0.5F, 0.75F, 1F)]
    [Arguments($"{Header}def c0, 0.125, 0, 0, 0\ndef c1, 0.375, 0, 0, 0\ndefi i0, 8, 0, 0, 0\nrep i0\nadd r0, r0, c0\nbreak_ge r0.x, c1.x\nendrep\n{Output}", 0.375F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.25, 0, 0, 0\ncall l0\n{Output}\nret\nlabel l0\nadd r0, r0, c0\nret", 0.25F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.25, 0, 0, 0\ndefb b0, false\ncallnz l0, b0\n{Output}\nret\nlabel l0\nadd r0, r0, c0\nret", 0F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.25, 0, 0, 0\ndefb b0, true\ncallnz l0, b0\n{Output}\nret\nlabel l0\nadd r0, r0, c0\nret", 0.25F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.0625, 0, 0, 0\ndefi i0, 2, 0, 0, 0\ndefi i1, 3, 0, 0, 0\nrep i0\nrep i1\nadd r0, r0, c0\nendrep\nendrep\n{Output}", 0.375F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.0625, 0, 0, 0\ndefi i0, 3, 0, 0, 0\ndefi i1, 3, 0, 1, 0\nrep i0\nloop aL, i1\nadd r0, r0, c0\nbreak\nendloop\nendrep\n{Output}", 0.1875F, 0F, 0F, 1F)]
    [Arguments($"{Header}def c0, 0.5, 0, 0, 1\ndsx r0, c0\n{Output}", 0F, 0F, 0F, 1F)]
    [Arguments("ps_3_0\ndef c0, 0, 0, 0, 1\ndefi i0, 2000000, 0, 0, 0\nrep i0\nnop\nendrep\nmov oC0, c0", 0F, 0F, 0F, 0F)]
    [Arguments("ps_3_0\ndef c0, 0.25, 0.5, 0.75, 1\nmov oC0, c0\nret\nmov oC0, c0_bx2", 0.25F, 0.5F, 0.75F, 1F)]
    public async Task FlowControlRunsInShaderModelThree(string shader, float red, float green, float blue, float alpha)
    {
        var output = RunShader(shader, 1, 1);
        await AssertPixel(output, 0, red, green, blue, alpha);
    }

    /// <summary>The pixel position and the texture coordinate reach the shader through vPos and the declared inputs.</summary>
    /// <param name="shader">The whole shader.</param>
    /// <param name="width">The width of the surface.</param>
    /// <param name="index">The index of the pixel that is checked.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ps_3_0\ndcl vPos.xy\ndef c0, 0.25, 0.25, 0, 1\nmul oC0, vPos, c0", 4, 2, 0.5F, 0F)]
    [Arguments("ps_3_0\ndcl vPos.xy\ndef c0, 0.25, 0.25, 0, 1\nmul oC0, vPos, c0", 4, 7, 0.75F, 0.25F)]
    [Arguments("ps_3_0\ndcl_texcoord v0\nmov oC0, v0", 4, 1, 0.375F, 0.25F)]
    [Arguments("ps_3_0\ndcl_texcoord v0\nmov oC0, v0", 4, 6, 0.625F, 0.75F)]
    [Arguments("ps_2_0\ndcl t0.xy\nmov oC0, t0", 4, 0, 0.125F, 0.25F)]
    public async Task PositionAndCoordinateReachTheShader(string shader, int width, int index, float red, float green)
    {
        var output = RunShader(shader, width, Two);
        await AssertPixel(output, index, red, green, 0F, 1F);
    }

    /// <summary>A shader that returns its input leaves every pixel unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PassThroughShaderReturnsTheInput()
    {
        byte[] input = [.. Red, .. Green, 0, 0, 128, 128, 0, 0, 0, 0];
        var output = RunShader("dcl t0.xy\ndcl_2d s0\ntexld r0, t0, s0\nmov oC0, r0", input.Length / Pixel, 1, input);
        await Assert.That(output.AsSpan().SequenceEqual(input)).IsTrue();
    }

    /// <summary>A shader that swaps the red and blue channels does so for every pixel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderCanSwapRedAndBlue()
    {
        byte[] input = [.. Red, .. Green];
        var output = RunShader("dcl t0.xy\ndcl_2d s0\ntexld r0, t0, s0\nmov r1, r0.zyxw\nmov oC0, r1", input.Length / Pixel, 1, input);
        await AssertPixel(output, 0, 0F, 0F, 1F, 1F);
        await AssertPixel(output, 1, 0F, 1F, 0F, 1F);
    }

    /// <summary>A shader multiplies a texture by a constant colour.</summary>
    /// <param name="red">The red of the constant, which the opaque white texture keeps.</param>
    /// <param name="green">The green of the constant.</param>
    /// <param name="blue">The blue of the constant.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1F, 0.5F, 0.25F)]
    [Arguments(0F, 1F, 0.75F)]
    public async Task ShaderCanMultiplyByAConstant(float red, float green, float blue)
    {
        byte[] white = [byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue];
        var constant = string.Create(CultureInfo.InvariantCulture, $"def c0, {red}, {green}, {blue}, 1\n");
        var output = RunShader($"{constant}dcl t0.xy\ndcl_2d s0\ntexld r0, t0, s0\nmul r0, r0, c0\nmov oC0, r0", 1, 1, white);
        await AssertPixel(output, 0, red, green, blue, 1F);
    }

    /// <summary>The constants of an effect replace the constants of the shader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectConstantsReplaceDefinedConstants()
    {
        var constants = new ShaderConstants();
        constants.SetFloat(0, new(Quarter, Half, ThreeQuarters, 1));
        var output = RunShader("def c0, 1, 1, 1, 1\nmov oC0, c0", 1, 1, constants: constants);
        await AssertPixel(output, 0, Quarter, Half, ThreeQuarters, 1F);
        var flowConstants = new ShaderConstants();
        flowConstants.SetBool(0, true);
        flowConstants.SetInt(0, new(Two, 0, 0, 0));
        var flow = RunShader("ps_3_0\ndef c0, 0.25, 0, 0, 1\nrep i0\nadd r0, r0, c0\nendrep\nif b0\nmov oC0.xyz, r0\nendif\nmov oC0.w, c0.w", 1, 1, constants: flowConstants);
        await AssertPixel(flow, 0, Half, 0F, 0F, 1F);
    }

    /// <summary>A shader blends two textures by a constant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderCanBlendTwoTextures()
    {
        var output = RunShader(
            "def c0, 0.25, 0.25, 0.25, 0.25\ndcl t0.xy\ndcl_2d s0\ndcl_2d s1\ntexld r1, t0, s0\ntexld r2, t0, s1\nlrp r0, c0, r1, r2\nmov oC0, r0",
            1,
            1,
            Red,
            Blue);
        await AssertPixel(output, 0, Quarter, 0F, ThreeQuarters, 1F);
    }

    /// <summary>A shader discards the pixels whose coordinate is negative, leaving them transparent.</summary>
    /// <param name="index">The index of the pixel.</param>
    /// <param name="alpha">The expected alpha.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0F)]
    [Arguments(1, 0F)]
    [Arguments(2, 1F)]
    [Arguments(3, 1F)]
    public async Task TexkillDiscardsPixels(int index, float alpha)
    {
        var white = new byte[Four * Pixel];
        Array.Fill(white, byte.MaxValue);
        var output = RunShader("def c0, -0.5, 0, 0, 0\ndcl t0.xy\ndcl_2d s0\nadd r1, t0, c0\ntexkill r1\ntexld r0, t0, s0\nmov oC0, r0", Four, 1, white);
        await AssertPixel(output, index, alpha, alpha, alpha, alpha);
    }

    /// <summary>Nearest sampling picks one texel while bilinear sampling blends the neighbours.</summary>
    /// <param name="bilinear">Whether the texture is sampled bilinearly.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, 0.5F, 0.5F)]
    [Arguments(false, 0F, 1F)]
    public async Task SamplingModeDecidesBetweenNearestAndBilinear(bool bilinear, float red, float green)
    {
        byte[] input = [.. Red, .. Green];
        var output = RunShader("def c0, 0.5, 0.5, 0, 1\ndcl_2d s0\nmov r1, c0\ntexld r0, r1, s0\nmov oC0, r0", 1, 1, input, bilinear: bilinear);
        await AssertPixel(output, 0, red, green, 0F, 1F);
    }

    /// <summary>Coordinates outside the texture read the edge texel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoordinatesOutsideTheTextureAreClamped()
    {
        byte[] input = [.. Red, .. Green];
        var output = RunShader("def c0, 3, -2, 0, 1\ndcl_2d s0\nmov r1, c0\ntexld r0, r1, s0\nmov oC0, r0", 1, 1, input);
        await AssertPixel(output, 0, 0F, 1F, 0F, 1F);
    }

    /// <summary>A projected texture load divides the coordinate by its last component.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProjectedTextureLoadDividesByW()
    {
        byte[] input = [.. Red, .. Green];
        var output = RunShader("def c0, 1.5, 0.5, 0, 2\ndcl_2d s0\nmov r1, c0\ntexldp r0, r1, s0\nmov oC0, r0", 1, 1, input, bilinear: false);
        await AssertPixel(output, 0, 0F, 1F, 0F, 1F);
    }

    /// <summary>A sampler without a texture reads transparent black with an alpha of one, as Direct3D defines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnboundSamplerReadsOpaqueBlack()
    {
        var output = RunShader("dcl t0.xy\ndcl_2d s2\ntexld r0, t0, s2\nmov oC0, r0", 1, 1);
        await AssertPixel(output, 0, 0F, 0F, 0F, 1F);
    }

    /// <summary>A surface large enough to run in parallel gives the same pixels as the formula for each pixel.</summary>
    /// <param name="column">The column of the pixel.</param>
    /// <param name="row">The row of the pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(LargeWidth - 1, LargeHeight - 1)]
    [Arguments(LargeWidth / 2, LargeHeight / 2)]
    [Arguments(LargeWidth - 1, 0)]
    public async Task LargeSurfacesRunInParallelWithTheSameResult(int column, int row)
    {
        var output = RunShader("dcl t0.xy\nmov oC0, t0", LargeWidth, LargeHeight);
        await AssertPixel(output, (row * LargeWidth) + column, (column + Half) / LargeWidth, (row + Half) / LargeHeight, 0F, 1F);
    }

    /// <summary>An output buffer that is too small is refused before any pixel is written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputBufferMustHoldTheSurface()
    {
        var executor = new PixelShaderExecutor(ShaderBytecodeReader.Parse(ShaderAssembler.Assemble("ps_2_0\nmov oC0, c0\n")));
        var samplers = new ShaderSampler[ShaderRegisterFile.SamplerCount];
        var constants = new ShaderConstants();
        var small = new byte[Pixel];
        await Assert.That(() => executor.Execute(constants, samplers, Two, Two, small)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => executor.Execute(constants, samplers, 0, Two, small)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Assembles and runs a shader.</summary>
    /// <param name="assembly">The assembly, which gets a ps_2_0 header when it has none.</param>
    /// <param name="width">The width of the surface.</param>
    /// <param name="height">The height of the surface.</param>
    /// <param name="first">The pixels of the texture at sampler zero, which is as high as the surface.</param>
    /// <param name="second">The pixels of the texture at sampler one.</param>
    /// <param name="bilinear">Whether the textures are sampled bilinearly.</param>
    /// <param name="constants">The constants of the effect.</param>
    /// <returns>The output pixels.</returns>
    private static byte[] RunShader(string assembly, int width, int height, byte[]? first = null, byte[]? second = null, bool bilinear = true, ShaderConstants? constants = null)
    {
        var text = assembly.StartsWith("ps_", StringComparison.Ordinal) ? assembly : $"ps_2_0\n{assembly}";
        var executor = new PixelShaderExecutor(ShaderBytecodeReader.Parse(ShaderAssembler.Assemble(text)));
        var samplers = new ShaderSampler[ShaderRegisterFile.SamplerCount];
        var textureWidth = first is null ? width : first.Length / Pixel / Math.Max(height, 1);
        samplers[0] = new(first, textureWidth, height, bilinear);
        samplers[1] = new(second, textureWidth, height, bilinear);
        var output = new byte[width * height * Pixel];
        executor.Execute(constants ?? new ShaderConstants(), samplers, width, height, output);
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
