// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>Holds the constant register values that a shader effect supplies to a pixel shader.</summary>
internal sealed class ShaderConstants
{
    /// <summary>Gets the float registers.</summary>
    internal Vector4[] Floats { get; } = new Vector4[ShaderRegisterFile.ConstCount];

    /// <summary>Gets which float registers hold a value.</summary>
    internal bool[] FloatSet { get; } = new bool[ShaderRegisterFile.ConstCount];

    /// <summary>Gets the integer registers.</summary>
    internal Vector4[] Ints { get; } = new Vector4[ShaderRegisterFile.IntCount];

    /// <summary>Gets which integer registers hold a value.</summary>
    internal bool[] IntSet { get; } = new bool[ShaderRegisterFile.IntCount];

    /// <summary>Gets the boolean registers.</summary>
    internal bool[] Bools { get; } = new bool[ShaderRegisterFile.BoolCount];

    /// <summary>Gets which boolean registers hold a value.</summary>
    internal bool[] BoolSet { get; } = new bool[ShaderRegisterFile.BoolCount];

    /// <summary>Copies every register that another set of constants holds.</summary>
    /// <param name="source">The constants to copy from.</param>
    internal void CopyFrom(ShaderConstants source)
    {
        for (var i = 0; i < source.FloatSet.Length; i++)
        {
            if (source.FloatSet[i])
            {
                SetFloat(i, source.Floats[i]);
            }
        }

        for (var i = 0; i < source.IntSet.Length; i++)
        {
            if (source.IntSet[i])
            {
                SetInt(i, source.Ints[i]);
            }

            if (source.BoolSet[i])
            {
                SetBool(i, source.Bools[i]);
            }
        }
    }

    /// <summary>Sets a float register.</summary>
    /// <param name="register">The register number.</param>
    /// <param name="value">The value.</param>
    internal void SetFloat(int register, Vector4 value)
    {
        Floats[register] = value;
        FloatSet[register] = true;
    }

    /// <summary>Sets an integer register.</summary>
    /// <param name="register">The register number.</param>
    /// <param name="value">The value.</param>
    internal void SetInt(int register, Vector4 value)
    {
        Ints[register] = value;
        IntSet[register] = true;
    }

    /// <summary>Sets a boolean register.</summary>
    /// <param name="register">The register number.</param>
    /// <param name="value">The value.</param>
    internal void SetBool(int register, bool value)
    {
        Bools[register] = value;
        BoolSet[register] = true;
    }
}
