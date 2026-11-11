// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media.Animation;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Holds the compiled pixel shader that a shader effect runs.</summary>
public sealed class PixelShader : Animatable
{
    /// <summary>Identifies the ShaderRenderMode dependency property.</summary>
    public static readonly DependencyProperty ShaderRenderModeProperty = DependencyProperty.Register(
        nameof(ShaderRenderMode),
        typeof(ShaderRenderMode),
        typeof(PixelShader),
        new(ShaderRenderMode.Auto));

    /// <summary>Identifies the UriSource dependency property.</summary>
    public static readonly DependencyProperty UriSourceProperty = DependencyProperty.Register(
        nameof(UriSource),
        typeof(Uri),
        typeof(PixelShader),
        new(null));

    /// <summary>Stores the handlers for the invalid-shader event.</summary>
    private static EventHandler _invalidPixelShaderEncountered;

    /// <summary>Occurs when the shader bytecode cannot be used.</summary>
    public static event EventHandler InvalidPixelShaderEncountered
    {
        add => _invalidPixelShaderEncountered += value;
        remove => _invalidPixelShaderEncountered -= value;
    }

    /// <summary>Gets or sets whether the shader runs on the GPU or in software.</summary>
    public ShaderRenderMode ShaderRenderMode
    {
        get => (ShaderRenderMode)GetValue(ShaderRenderModeProperty);
        set => SetValue(ShaderRenderModeProperty, value);
    }

    /// <summary>Gets or sets the location of the compiled shader bytecode.</summary>
    public Uri UriSource
    {
        get => (Uri)GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    /// <summary>Gets the compiled shader bytecode that was read from a stream.</summary>
    internal byte[] Bytecode { get; private set; }

    /// <summary>Creates a copy of this shader that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new PixelShader Clone() => (PixelShader)base.Clone();

    /// <summary>Creates a copy of this shader that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new PixelShader CloneCurrentValue() => (PixelShader)base.CloneCurrentValue();

    /// <summary>Reads the compiled shader bytecode from a stream.</summary>
    /// <param name="source">The stream that contains the compiled shader.</param>
    public void SetStreamSource(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        Bytecode = buffer.ToArray();
    }

    /// <summary>Copies the shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Copies the current shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Creates a new pixel shader for the freezable infrastructure.</summary>
    /// <returns>A new pixel shader.</returns>
    protected override Freezable CreateInstanceCore() => new PixelShader();

    /// <summary>Copies the frozen shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Copies the current frozen shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Copies the render mode, source and bytecode from another shader.</summary>
    /// <param name="source">The shader to copy from.</param>
    private void CopySettings(PixelShader source)
    {
        ShaderRenderMode = source.ShaderRenderMode;
        UriSource = source.UriSource;
        Bytecode = source.Bytecode;
    }
}

#nullable restore annotations
