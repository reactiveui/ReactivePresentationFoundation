// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using RPF.Presentation.Shaders;

namespace RPF.Presentation;

/// <summary>
/// Runs the pixel shader of a <see cref="ShaderEffect"/> over rendered pixels. This is an RPF addition that renderers use: WPF has no equivalent.
/// A renderer rasterizes the element and each sampler brush to premultiplied BGRA surfaces of the same size, then calls <see cref="Execute"/>.
/// </summary>
public sealed class ShaderEffectExecutor
{
    /// <summary>The effect.</summary>
    private readonly ShaderEffect _effect;

    /// <summary>The compiled shader.</summary>
    private readonly PixelShaderExecutor _executor;

    /// <summary>Initializes a new instance of the <see cref="ShaderEffectExecutor"/> class.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="executor">The compiled shader of the effect.</param>
    private ShaderEffectExecutor(ShaderEffect effect, PixelShaderExecutor executor)
    {
        _effect = effect;
        _executor = executor;
    }

    /// <summary>Gets the number of sampler registers.</summary>
    public static int SamplerCount => ShaderRegisterFile.SamplerCount;

    /// <summary>Creates an executor for an effect.</summary>
    /// <param name="effect">The effect, or null.</param>
    /// <returns>
    /// The executor, or null when the effect is not a shader effect, has no shader, has a shader that is not valid
    /// (which raises the invalid pixel shader event), or requires hardware rendering. A renderer draws the content unchanged then.
    /// </returns>
    public static ShaderEffectExecutor? TryCreate(Effect? effect)
    {
        return effect is ShaderEffect shaderEffect && shaderEffect.GetShaderExecutor() is { } executor ? new(shaderEffect, executor) : null;
    }

    /// <summary>Gets the bounds that the effect output covers for content with the given bounds, which the padding extends.</summary>
    /// <param name="contentBounds">The bounds of the content.</param>
    /// <returns>The bounds of the output.</returns>
    public Rect GetRenderBounds(Rect contentBounds) => _effect.GetRenderBounds(contentBounds);

    /// <summary>Gets whether the shader reads a sampler register.</summary>
    /// <param name="register">The sampler register.</param>
    /// <returns>Whether the shader reads it.</returns>
    public bool IsSamplerUsed(int register) => (uint)register < (uint)SamplerCount && (_executor.Program.UsedSamplers & (1 << register)) != 0;

    /// <summary>Gets whether a sampler register reads the rendered element. A register that no property has set reads it too, as it is the default value of every sampler property.</summary>
    /// <param name="register">The sampler register.</param>
    /// <returns>Whether the register reads the rendered element.</returns>
    public bool IsImplicitInput(int register) => !_effect.TryGetSampler(register, out var brush, out _) || ReferenceEquals(brush, Effect.ImplicitInput);

    /// <summary>Gets the brush that a sampler register reads.</summary>
    /// <param name="register">The sampler register.</param>
    /// <returns>The brush, or null when the register reads the rendered element or nothing.</returns>
    public Brush? GetSamplerBrush(int register) =>
        _effect.TryGetSampler(register, out var brush, out _) && !ReferenceEquals(brush, Effect.ImplicitInput) ? brush : null;

    /// <summary>Runs the shader for every pixel of a surface.</summary>
    /// <param name="width">The width of the surface in pixels.</param>
    /// <param name="height">The height of the surface in pixels.</param>
    /// <param name="samplerPixels">The premultiplied BGRA pixels for each sampler register, which are the same size as the surface; an entry is null for a register that reads nothing.</param>
    /// <param name="output">The output pixels, premultiplied BGRA, which are the same size as the surface.</param>
    public void Execute(int width, int height, byte[]?[] samplerPixels, byte[] output)
    {
        ArgumentNullException.ThrowIfNull(samplerPixels);
        var samplers = new ShaderSampler[SamplerCount];
        for (var register = 0; register < samplers.Length; register++)
        {
            var pixels = register < samplerPixels.Length ? samplerPixels[register] : null;
            _ = _effect.TryGetSampler(register, out _, out var mode);
            samplers[register] = new(pixels, width, height, mode != SamplingMode.NearestNeighbor);
        }

        _executor.Execute(_effect.CreateConstants(width, height), samplers, width, height, output);
    }
}
