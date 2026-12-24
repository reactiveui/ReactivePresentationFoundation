// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Applies a pixel shader to the content that an effect is applied to. The shader runs in software on every platform: see docs/graphics/effects.md.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract shader effect base whose contract is supplied by the framework.")]
public abstract partial class ShaderEffect : Effect
{
    /// <summary>Identifies the PixelShader dependency property.</summary>
    protected static readonly DependencyProperty PixelShaderProperty = DependencyProperty.Register(
        nameof(PixelShader),
        typeof(PixelShader),
        typeof(ShaderEffect),
        new(null, OnPixelShaderChanged));

    /// <summary>The register index that a derivative register holds when none is used.</summary>
    private const int NoRegisterIndex = -1;

    /// <summary>Stores the derivative texture coordinate register index.</summary>
    private int _ddxUvDdyUvRegisterIndex = NoRegisterIndex;

    /// <summary>Stores the bottom padding.</summary>
    private double _paddingBottom;

    /// <summary>Stores the left padding.</summary>
    private double _paddingLeft;

    /// <summary>Stores the right padding.</summary>
    private double _paddingRight;

    /// <summary>Stores the top padding.</summary>
    private double _paddingTop;

    /// <summary>Initializes a new instance of the <see cref="ShaderEffect"/> class.</summary>
    protected ShaderEffect()
    {
    }

    /// <summary>Gets or sets the register index of the derivative texture coordinates, or minus one when none is used.</summary>
    protected int DdxUvDdyUvRegisterIndex
    {
        get => _ddxUvDdyUvRegisterIndex;
        set
        {
            WritePreamble();
            _ddxUvDdyUvRegisterIndex = value;
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the padding added below the content, which must not be negative.</summary>
    protected double PaddingBottom
    {
        get => _paddingBottom;
        set
        {
            WritePreamble();
            _paddingBottom = ValidPadding(value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the padding added to the left of the content, which must not be negative.</summary>
    protected double PaddingLeft
    {
        get => _paddingLeft;
        set
        {
            WritePreamble();
            _paddingLeft = ValidPadding(value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the padding added to the right of the content, which must not be negative.</summary>
    protected double PaddingRight
    {
        get => _paddingRight;
        set
        {
            WritePreamble();
            _paddingRight = ValidPadding(value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the padding added above the content, which must not be negative.</summary>
    protected double PaddingTop
    {
        get => _paddingTop;
        set
        {
            WritePreamble();
            _paddingTop = ValidPadding(value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the pixel shader that the effect applies.</summary>
    protected PixelShader PixelShader
    {
        get => (PixelShader)GetValue(PixelShaderProperty);
        set => SetValue(PixelShaderProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new ShaderEffect Clone() => (ShaderEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new ShaderEffect CloneCurrentValue() => (ShaderEffect)base.CloneCurrentValue();

    /// <summary>Gets the bounds of the rendered content, which the padding around the content extends.</summary>
    /// <param name="contentBounds">The bounds of the content.</param>
    /// <returns>The content bounds extended by the padding.</returns>
    internal override Rect GetRenderBounds(Rect contentBounds) =>
        new(
            contentBounds.Left - PaddingLeft,
            contentBounds.Top - PaddingTop,
            contentBounds.Width + PaddingLeft + PaddingRight,
            contentBounds.Height + PaddingTop + PaddingBottom);

    /// <summary>Gets a callback that runs when a pixel shader constant changes.</summary>
    /// <param name="floatRegisterIndex">The float register the constant is stored in.</param>
    /// <returns>The property changed callback.</returns>
    protected static PropertyChangedCallback PixelShaderConstantCallback(int floatRegisterIndex) =>
        (d, e) => (d as ShaderEffect)?.UpdateShaderConstant(e.Property, e.NewValue, floatRegisterIndex);

    /// <summary>Gets a callback that runs when a pixel shader sampler input changes, using the default sampling mode.</summary>
    /// <param name="samplerRegisterIndex">The sampler register the input is stored in.</param>
    /// <returns>The property changed callback.</returns>
    protected static PropertyChangedCallback PixelShaderSamplerCallback(int samplerRegisterIndex) =>
        PixelShaderSamplerCallback(samplerRegisterIndex, SamplingMode.Auto);

    /// <summary>Gets a callback that runs when a pixel shader sampler input changes.</summary>
    /// <param name="samplerRegisterIndex">The sampler register the input is stored in.</param>
    /// <param name="samplingMode">The sampling mode of the input.</param>
    /// <returns>The property changed callback.</returns>
    protected static PropertyChangedCallback PixelShaderSamplerCallback(int samplerRegisterIndex, SamplingMode samplingMode) =>
        (d, e) => (d as ShaderEffect)?.UpdateShaderSampler(e, samplerRegisterIndex, samplingMode);

    /// <summary>Registers a sampler input property that uses the default sampling mode.</summary>
    /// <param name="dpName">The name of the property.</param>
    /// <param name="ownerType">The type that owns the property.</param>
    /// <param name="samplerRegisterIndex">The sampler register the input is stored in.</param>
    /// <returns>The registered property.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1305", Justification = "Preserve the pinned WPF parameter name for named callers.")]
    protected static DependencyProperty RegisterPixelShaderSamplerProperty(string dpName, Type ownerType, int samplerRegisterIndex) =>
        RegisterPixelShaderSamplerProperty(dpName, ownerType, samplerRegisterIndex, SamplingMode.Auto);

    /// <summary>Registers a sampler input property.</summary>
    /// <param name="dpName">The name of the property.</param>
    /// <param name="ownerType">The type that owns the property.</param>
    /// <param name="samplerRegisterIndex">The sampler register the input is stored in.</param>
    /// <param name="samplingMode">The sampling mode of the input.</param>
    /// <returns>The registered property.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1305", Justification = "Preserve the pinned WPF parameter name for named callers.")]
    protected static DependencyProperty RegisterPixelShaderSamplerProperty(string dpName, Type ownerType, int samplerRegisterIndex, SamplingMode samplingMode) =>
        DependencyProperty.Register(
            dpName,
            typeof(Brush),
            ownerType,
            new(Effect.ImplicitInput, PixelShaderSamplerCallback(samplerRegisterIndex, samplingMode)),
            ValidateSampler);

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <param name="sourceFreezable">The effect to copy from.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFields((ShaderEffect)sourceFreezable);
    }

    /// <summary>Copies the current values of another effect of the same type.</summary>
    /// <param name="sourceFreezable">The effect to copy from.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFields((ShaderEffect)sourceFreezable);
    }

    /// <summary>Creates a new effect of the same type for the freezable infrastructure.</summary>
    /// <returns>A new effect of the same type.</returns>
    protected override Freezable CreateInstanceCore() => RPF.ShaderEffectTypeRegistry.Create(GetType());

    /// <summary>Copies the frozen properties of another effect of the same type.</summary>
    /// <param name="sourceFreezable">The effect to copy from.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFields((ShaderEffect)sourceFreezable);
    }

    /// <summary>Copies the current frozen values of another effect of the same type.</summary>
    /// <param name="sourceFreezable">The effect to copy from.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFields((ShaderEffect)sourceFreezable);
    }

    /// <summary>Updates the pixel shader with a changed value, by running the change callback of the property again with the current value.</summary>
    /// <param name="dp">The property whose value changed.</param>
    protected void UpdateShaderValue(DependencyProperty dp)
    {
        if (dp is null)
        {
            return;
        }

        WritePreamble();
        var value = GetValue(dp);
        dp.GetMetadata(this)?.PropertyChangedCallback?.Invoke(this, new(dp, value, value));
        WritePostscript();
    }

    /// <summary>Checks that a padding is not negative. NaN is accepted, as it is in WPF.</summary>
    /// <param name="value">The padding to check.</param>
    /// <returns>The padding.</returns>
    private static double ValidPadding(double value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Padding must be non-negative.");
        }

        return value;
    }

    /// <summary>Checks that a sampler input is null, the implicit input, or a brush that a pixel shader can sample.</summary>
    /// <param name="value">The input to check.</param>
    /// <returns>Whether the input is valid.</returns>
    private static bool ValidateSampler(object value) =>
        value is null
        || ReferenceEquals(value, Effect.ImplicitInput)
        || value is BitmapCacheBrush
        || value is VisualBrush
        || value is ImageBrush;

    /// <summary>Tracks the shader of an effect so that a switch to shader model two is checked against the registers in use.</summary>
    /// <param name="d">The effect.</param>
    /// <param name="e">The change.</param>
    private static void OnPixelShaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var effect = (ShaderEffect)d;
        if (e.OldValue is PixelShader oldShader)
        {
            oldShader.ShaderBytecodeChanged -= effect.OnPixelShaderBytecodeChanged;
        }

        var newShader = e.NewValue as PixelShader;
        newShader?.ShaderBytecodeChanged += effect.OnPixelShaderBytecodeChanged;
        effect.OnPixelShaderBytecodeChanged(newShader, EventArgs.Empty);
    }

    /// <summary>Copies the fields of another effect into this one.</summary>
    /// <param name="source">The effect to copy from.</param>
    private void CopyFields(ShaderEffect source)
    {
        _ddxUvDdyUvRegisterIndex = source._ddxUvDdyUvRegisterIndex;
        _paddingBottom = source._paddingBottom;
        _paddingLeft = source._paddingLeft;
        _paddingRight = source._paddingRight;
        _paddingTop = source._paddingTop;
        CopyRegisters(source);
    }
}

#nullable restore annotations
