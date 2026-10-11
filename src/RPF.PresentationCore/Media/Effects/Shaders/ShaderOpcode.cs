// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The Direct3D 9 pixel shader instruction opcodes the shader virtual machine understands.</summary>
internal enum ShaderOpcode
{
    /// <summary>Does nothing.</summary>
    Nop = 0,

    /// <summary>Copies a value.</summary>
    Mov = 1,

    /// <summary>Adds two values.</summary>
    Add = 2,

    /// <summary>Subtracts two values.</summary>
    Sub = 3,

    /// <summary>Multiplies two values and adds a third.</summary>
    Mad = 4,

    /// <summary>Multiplies two values.</summary>
    Mul = 5,

    /// <summary>Computes the reciprocal of a scalar.</summary>
    Rcp = 6,

    /// <summary>Computes the reciprocal square root of a scalar.</summary>
    Rsq = 7,

    /// <summary>Computes a three component dot product.</summary>
    Dp3 = 8,

    /// <summary>Computes a four component dot product.</summary>
    Dp4 = 9,

    /// <summary>Takes the smaller of two values.</summary>
    Min = 10,

    /// <summary>Takes the larger of two values.</summary>
    Max = 11,

    /// <summary>Sets one when the first value is less than the second.</summary>
    Slt = 12,

    /// <summary>Sets one when the first value is greater than or equal to the second.</summary>
    Sge = 13,

    /// <summary>Computes two raised to a scalar power.</summary>
    Exp = 14,

    /// <summary>Computes the base two logarithm of a scalar.</summary>
    Log = 15,

    /// <summary>Computes lighting coefficients.</summary>
    Lit = 16,

    /// <summary>Computes distance vector components.</summary>
    Dst = 17,

    /// <summary>Interpolates linearly between two values.</summary>
    Lrp = 18,

    /// <summary>Takes the fractional part.</summary>
    Frc = 19,

    /// <summary>Multiplies a vector by a four by four matrix.</summary>
    M4x4 = 20,

    /// <summary>Multiplies a vector by a four by three matrix.</summary>
    M4x3 = 21,

    /// <summary>Multiplies a vector by a three by four matrix.</summary>
    M3x4 = 22,

    /// <summary>Multiplies a vector by a three by three matrix.</summary>
    M3x3 = 23,

    /// <summary>Multiplies a vector by a three by two matrix.</summary>
    M3x2 = 24,

    /// <summary>Calls a subroutine.</summary>
    Call = 25,

    /// <summary>Calls a subroutine when a boolean register is set.</summary>
    Callnz = 26,

    /// <summary>Starts a counted loop with a loop counter register.</summary>
    Loop = 27,

    /// <summary>Returns from a subroutine.</summary>
    Ret = 28,

    /// <summary>Ends a counted loop.</summary>
    Endloop = 29,

    /// <summary>Marks a subroutine entry.</summary>
    Label = 30,

    /// <summary>Declares a register.</summary>
    Dcl = 31,

    /// <summary>Raises a scalar to a power.</summary>
    Pow = 32,

    /// <summary>Computes a cross product.</summary>
    Crs = 33,

    /// <summary>Computes the sign.</summary>
    Sgn = 34,

    /// <summary>Takes the absolute value.</summary>
    Abs = 35,

    /// <summary>Normalizes a vector.</summary>
    Nrm = 36,

    /// <summary>Computes a sine and cosine.</summary>
    Sincos = 37,

    /// <summary>Starts a counted repeat block.</summary>
    Rep = 38,

    /// <summary>Ends a counted repeat block.</summary>
    Endrep = 39,

    /// <summary>Starts a conditional block on a boolean register.</summary>
    If = 40,

    /// <summary>Starts a conditional block on a comparison.</summary>
    Ifc = 41,

    /// <summary>Starts the alternative of a conditional block.</summary>
    Else = 42,

    /// <summary>Ends a conditional block.</summary>
    Endif = 43,

    /// <summary>Leaves the innermost loop.</summary>
    Break = 44,

    /// <summary>Leaves the innermost loop when a comparison holds.</summary>
    Breakc = 45,

    /// <summary>Leaves the innermost loop when the predicate holds.</summary>
    Breakp = 96,

    /// <summary>Defines a boolean constant.</summary>
    Defb = 47,

    /// <summary>Defines an integer constant.</summary>
    Defi = 48,

    /// <summary>Discards the pixel when a coordinate is negative.</summary>
    Texkill = 65,

    /// <summary>Samples a texture.</summary>
    Texld = 66,

    /// <summary>Selects by comparison with one half.</summary>
    Cnd = 80,

    /// <summary>Defines a float constant.</summary>
    Def = 81,

    /// <summary>Selects by sign.</summary>
    Cmp = 88,

    /// <summary>Computes a two component dot product plus a scalar.</summary>
    Dp2add = 90,

    /// <summary>Computes the horizontal derivative.</summary>
    Dsx = 91,

    /// <summary>Computes the vertical derivative.</summary>
    Dsy = 92,

    /// <summary>Samples a texture with explicit gradients.</summary>
    Texldd = 93,

    /// <summary>Sets the predicate register by comparison.</summary>
    Setp = 94,

    /// <summary>Samples a texture with an explicit level of detail.</summary>
    Texldl = 95,
}
