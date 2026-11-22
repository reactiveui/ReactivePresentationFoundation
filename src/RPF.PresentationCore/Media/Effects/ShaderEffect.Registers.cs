// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Effects/ShaderEffect.cs.
using System.Numerics;
using System.Windows.Media.Media3D;
using RPF.Presentation.Shaders;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Stores the constant and sampler registers that the properties of a shader effect feed to its pixel shader.</summary>
public abstract partial class ShaderEffect
{
    /// <summary>The number of float registers of a shader model two shader.</summary>
    private const int ModelTwoFloatLimit = 32;

    /// <summary>The number of float registers of a shader model three shader.</summary>
    private const int ModelThreeFloatLimit = 224;

    /// <summary>The number of integer registers of a shader model three shader.</summary>
    private const int ModelThreeIntLimit = 16;

    /// <summary>The number of boolean registers of a shader model three shader.</summary>
    private const int ModelThreeBoolLimit = 16;

    /// <summary>The number of sampler registers that WPF allows for a shader model two shader.</summary>
    private const int ModelTwoSamplerLimit = 4;

    /// <summary>The number of sampler registers that WPF allows for a shader model three shader.</summary>
    private const int ModelThreeSamplerLimit = 8;

    /// <summary>The number of channel values.</summary>
    private const float ChannelMaximum = 255F;

    /// <summary>The message of a float register that does not exist in shader model two.</summary>
    private const string ModelTwoFloatMessage = "Pixel Shader Model 2.0 requires floating point constants to be in registers [0-31].";

    /// <summary>The message of a sampler input that a pixel shader cannot sample.</summary>
    private const string SamplerTypeMessage = "Pixel shader sampler must be Effect.ImplicitInput, or an instance of BitmapCacheBrush, VisualBrush, or ImageBrush.";

    /// <summary>The message of a sampler register that does not exist in shader model two.</summary>
    private const string ModelTwoSamplerMessage = "Pixel Shader Model 2.0 requires sampler constants to be in registers [0-3].";

    /// <summary>The message of a sampler register that does not exist in shader model three.</summary>
    private const string ModelThreeSamplerMessage = "Pixel Shader Model 3.0 requires sampler constants to be in registers [0-7].";

    /// <summary>Stores the constant registers that the effect properties set.</summary>
    private ShaderConstants _constants = new();

    /// <summary>Stores the brush of each sampler register.</summary>
    private Brush[] _samplerBrushes = new Brush[ModelThreeSamplerLimit];

    /// <summary>Stores the sampling mode of each sampler register.</summary>
    private SamplingMode[] _samplerModes = new SamplingMode[ModelThreeSamplerLimit];

    /// <summary>Stores which sampler registers a property has set.</summary>
    private bool[] _samplerSet = new bool[ModelThreeSamplerLimit];

    /// <summary>Gets the constant registers that the effect properties set.</summary>
    internal ShaderConstants ShaderConstants => _constants;

    /// <summary>Gets the kind of register that a property type is stored in.</summary>
    /// <param name="type">The property type.</param>
    /// <param name="pixelShader">The shader, which decides whether integer and boolean registers exist.</param>
    /// <returns>The register kind, or <see cref="ShaderConstantKind.None"/> when the type is not allowed.</returns>
    internal static ShaderConstantKind DetermineShaderConstantKind(Type type, PixelShader pixelShader)
    {
        if (IsFloatType(type))
        {
            return ShaderConstantKind.Float;
        }

        if (pixelShader is null || pixelShader.ShaderMajorVersion < ShaderTokens.ShaderModelThree)
        {
            return ShaderConstantKind.None;
        }

        if (type == typeof(bool))
        {
            return ShaderConstantKind.Bool;
        }

        return IsIntegerType(type) ? ShaderConstantKind.Int : ShaderConstantKind.None;
    }

    /// <summary>Converts a property value to the four floats of a float register.</summary>
    /// <param name="value">The value, which is one of the types that <see cref="DetermineShaderConstantKind"/> accepts as a float register.</param>
    /// <returns>The register value. A scalar fills every component, and components that a value does not have are one.</returns>
    internal static Vector4 ConvertValueToVector(object value) => value switch
    {
        double scalar => new((float)scalar),
        float single => new(single),
        Color color => new(color.R / ChannelMaximum, color.G / ChannelMaximum, color.B / ChannelMaximum, color.A / ChannelMaximum),
        Point point => new((float)point.X, (float)point.Y, 1, 1),
        Size size => new((float)size.Width, (float)size.Height, 1, 1),
        Vector vector => new((float)vector.X, (float)vector.Y, 1, 1),
        Point3D point3 => new((float)point3.X, (float)point3.Y, (float)point3.Z, 1),
        Vector3D vector3 => new((float)vector3.X, (float)vector3.Y, (float)vector3.Z, 1),
        Point4D point4 => new((float)point4.X, (float)point4.Y, (float)point4.Z, (float)point4.W),
        _ => Vector4.One,
    };

    /// <summary>Converts a property value to the integer that fills an integer register.</summary>
    /// <param name="value">The value, which is one of the integer types.</param>
    /// <returns>The integer, which wraps for values that do not fit, as WPF does.</returns>
    internal static int ConvertValueToInt(object value) => value switch
    {
        long number => (int)number,
        ulong number => (int)number,
        uint number => (int)number,
        short number => number,
        ushort number => number,
        byte number => number,
        sbyte number => number,
        char character => character,
        _ => (int)value,
    };

    /// <summary>Gets the compiled pixel shader of the effect.</summary>
    /// <returns>The shader, or null when the effect has no shader, the shader is not valid, or the shader requires hardware rendering, which does not exist here.</returns>
    internal PixelShaderExecutor GetShaderExecutor()
    {
        var shader = PixelShader;
        return shader is null || shader.ShaderRenderMode == ShaderRenderMode.HardwareOnly ? null : shader.GetExecutor();
    }

    /// <summary>Creates the constants to run the shader with, which are the registers the properties set and the derivative register.</summary>
    /// <param name="width">The width of the surface in pixels.</param>
    /// <param name="height">The height of the surface in pixels.</param>
    /// <returns>The constants.</returns>
    internal ShaderConstants CreateConstants(int width, int height)
    {
        var constants = new ShaderConstants();
        constants.CopyFrom(_constants);
        if (DdxUvDdyUvRegisterIndex is >= 0 and < ShaderRegisterFile.ConstCount)
        {
            constants.SetFloat(DdxUvDdyUvRegisterIndex, new(1F / width, 0, 0, 1F / height));
        }

        return constants;
    }

    /// <summary>Gets the brush that a sampler register samples.</summary>
    /// <param name="register">The sampler register.</param>
    /// <param name="brush">The brush, which is null when the property was set to null.</param>
    /// <param name="mode">The sampling mode.</param>
    /// <returns>Whether a property has set the register.</returns>
    internal bool TryGetSampler(int register, out Brush brush, out SamplingMode mode)
    {
        brush = null;
        mode = SamplingMode.Auto;
        if ((uint)register >= (uint)_samplerSet.Length || !_samplerSet[register])
        {
            return false;
        }

        brush = _samplerBrushes[register];
        mode = _samplerModes[register];
        return true;
    }

    /// <summary>Checks whether a type is stored in a float register.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsFloatType(Type type) =>
        type == typeof(double) || type == typeof(float) || type == typeof(Color) || type == typeof(Point) || type == typeof(Size) || IsVectorType(type);

    /// <summary>Checks whether a type is a vector or three dimensional point or vector.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsVectorType(Type type) => type == typeof(Vector) || type == typeof(Point3D) || type == typeof(Vector3D) || type == typeof(Point4D);

    /// <summary>Checks whether a type is one of the integer types that a shader model three integer register accepts.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsIntegerType(Type type) =>
        type == typeof(int) || type == typeof(uint) || type == typeof(byte) || type == typeof(sbyte) || type == typeof(long) ||
        type == typeof(ulong) || type == typeof(short) || type == typeof(ushort) || type == typeof(char);

    /// <summary>Checks that a sampler input is null, the implicit input, or a brush that a pixel shader can sample.</summary>
    /// <param name="brush">The input.</param>
    private static void CheckSamplerBrush(object brush) =>
        _ = brush is null or VisualBrush or BitmapCacheBrush or ImplicitInputBrush or ImageBrush ? 0 : throw new ArgumentException(SamplerTypeMessage, nameof(brush));

    /// <summary>Stores a constant that a property changed in the register the property is bound to.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="newValue">The new value.</param>
    /// <param name="registerIndex">The register the property is bound to.</param>
    private void UpdateShaderConstant(DependencyProperty dp, object newValue, int registerIndex)
    {
        WritePreamble();
        var kind = DetermineShaderConstantKind(dp.PropertyType, PixelShader);
        if (kind == ShaderConstantKind.None)
        {
            throw new InvalidOperationException($"Shader constant of type '{dp.PropertyType.Name}' is not allowed.");
        }

        CheckConstantRegister(kind, registerIndex, dp);
        if (kind == ShaderConstantKind.Float)
        {
            _constants.SetFloat(registerIndex, ConvertValueToVector(newValue));
        }
        else if (kind == ShaderConstantKind.Int)
        {
            _constants.SetInt(registerIndex, new(ConvertValueToInt(newValue)));
        }
        else
        {
            _constants.SetBool(registerIndex, (bool)newValue);
        }

        WritePostscript();
    }

    /// <summary>Checks that a constant register exists in the shader model of the effect.</summary>
    /// <param name="kind">The kind of register.</param>
    /// <param name="registerIndex">The register.</param>
    /// <param name="dp">The property, which is named in the exception.</param>
    private void CheckConstantRegister(ShaderConstantKind kind, int registerIndex, DependencyProperty dp)
    {
        var modelThree = PixelShader is { ShaderMajorVersion: >= ShaderTokens.ShaderModelThree };
        var (limit, message) = kind switch
        {
            ShaderConstantKind.Float when modelThree => (ModelThreeFloatLimit, "Pixel Shader Model 3.0 requires floating point constants to be in registers [0-223]."),
            ShaderConstantKind.Int => (ModelThreeIntLimit, "Pixel Shader Model 3.0 requires integer constants to be in registers [0-15]."),
            ShaderConstantKind.Bool => (ModelThreeBoolLimit, "Pixel Shader Model 3.0 requires boolean constants to be in registers [0-15]."),
            _ => (ModelTwoFloatLimit, ModelTwoFloatMessage),
        };

        _ = registerIndex is >= 0 && registerIndex < limit ? 0 : throw new ArgumentException(message, nameof(dp));
    }

    /// <summary>Stores a brush that a sampler property changed in the register the property is bound to.</summary>
    /// <param name="e">The change.</param>
    /// <param name="registerIndex">The sampler register the property is bound to.</param>
    /// <param name="samplingMode">The sampling mode of the register.</param>
    private void UpdateShaderSampler(DependencyPropertyChangedEventArgs e, int registerIndex, SamplingMode samplingMode)
    {
        if (Equals(e.OldValue, e.NewValue))
        {
            return;
        }

        WritePreamble();
        CheckSamplerBrush(e.NewValue);
        CheckSamplerRegister(registerIndex);
        _samplerBrushes[registerIndex] = (Brush)e.NewValue;
        _samplerModes[registerIndex] = samplingMode;
        _samplerSet[registerIndex] = true;
        WritePostscript();
    }

    /// <summary>Checks that a sampler register exists in the shader model of the effect.</summary>
    /// <param name="registerIndex">The register.</param>
    private void CheckSamplerRegister(int registerIndex)
    {
        var modelThree = PixelShader is { ShaderMajorVersion: >= ShaderTokens.ShaderModelThree };
        var limit = modelThree ? ModelThreeSamplerLimit : ModelTwoSamplerLimit;
        var message = modelThree ? ModelThreeSamplerMessage : ModelTwoSamplerMessage;
        _ = registerIndex is >= 0 && registerIndex < limit ? 0 : throw new ArgumentException(message);
    }

    /// <summary>Checks that a shader of model 2.0 does not use registers that only shader model 3.0 has.</summary>
    /// <param name="sender">The shader.</param>
    /// <param name="e">The event data.</param>
    private void OnPixelShaderBytecodeChanged(object sender, EventArgs e)
    {
        var tooManyRegisters = sender is PixelShader { ShaderMajorVersion: ShaderTokens.ShaderModelTwo, ShaderMinorVersion: 0 } && UsesModelThreeRegisters();
        _ = tooManyRegisters
            ? throw new InvalidOperationException("A pixel shader using Pixel Shader Model 2.0 cannot be set because registers only available in Pixel Shader Model 3.0 are being used.")
            : 0;
    }

    /// <summary>Checks whether any register that shader model 2.0 does not have is set.</summary>
    /// <returns>Whether one is.</returns>
    private bool UsesModelThreeRegisters()
    {
        if (Array.IndexOf(_constants.IntSet, true) >= 0 || Array.IndexOf(_constants.BoolSet, true) >= 0)
        {
            return true;
        }

        return Array.IndexOf(_constants.FloatSet, true, ModelTwoFloatLimit) >= 0 || Array.IndexOf(_samplerSet, true, ModelTwoSamplerLimit) >= 0;
    }

    /// <summary>Copies the registers of another effect into this one.</summary>
    /// <param name="source">The effect to copy from.</param>
    private void CopyRegisters(ShaderEffect source)
    {
        _constants = new();
        _constants.CopyFrom(source._constants);
        _samplerBrushes = (Brush[])source._samplerBrushes.Clone();
        _samplerModes = (SamplingMode[])source._samplerModes.Clone();
        _samplerSet = (bool[])source._samplerSet.Clone();
    }
}

#nullable restore annotations
