// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The comparison of the shader machine, which flow control and setp share.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>Applies a comparison code to two numbers.</summary>
    /// <param name="a">The first number.</param>
    /// <param name="b">The second number.</param>
    /// <param name="code">The comparison code.</param>
    /// <returns>Whether the comparison holds.</returns>
    private static bool Holds(float a, float b, byte code) => code switch
    {
        CompareGreater => a > b,
        CompareEqual => MathF.Abs(a - b) <= float.Epsilon,
        CompareGreaterEqual => a >= b,
        CompareLess => a < b,
        CompareNotEqual => MathF.Abs(a - b) > float.Epsilon,
        _ => a <= b,
    };
}
