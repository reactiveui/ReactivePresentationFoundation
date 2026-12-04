// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The Direct3D 9 source register modifiers.</summary>
internal enum ShaderSourceModifier
{
    /// <summary>No modifier.</summary>
    None = 0,

    /// <summary>Negates the value.</summary>
    Negate = 1,

    /// <summary>Subtracts one half.</summary>
    Bias = 2,

    /// <summary>Subtracts one half and negates.</summary>
    BiasNegate = 3,

    /// <summary>Subtracts one half and doubles.</summary>
    Sign = 4,

    /// <summary>Subtracts one half, doubles and negates.</summary>
    SignNegate = 5,

    /// <summary>Subtracts from one.</summary>
    Complement = 6,

    /// <summary>Doubles the value.</summary>
    Times2 = 7,

    /// <summary>Doubles and negates.</summary>
    Times2Negate = 8,

    /// <summary>Takes the absolute value.</summary>
    Absolute = 11,

    /// <summary>Takes the absolute value and negates.</summary>
    AbsoluteNegate = 12,

    /// <summary>Inverts a predicate; only a predicate register has it.</summary>
    Not = 13,
}
