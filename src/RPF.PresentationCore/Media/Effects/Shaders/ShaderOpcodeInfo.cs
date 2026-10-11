// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Describes the operand layout, the mnemonic and the interpreter family of a shader opcode.</summary>
/// <param name="Opcode">The opcode.</param>
/// <param name="Mnemonic">The assembly mnemonic.</param>
/// <param name="HasDestination">Whether the instruction has a destination token.</param>
/// <param name="MinSources">The smallest number of source tokens.</param>
/// <param name="MaxSources">The largest number of source tokens.</param>
/// <param name="Family">The interpreter family.</param>
internal readonly record struct ShaderOpcodeInfo(ShaderOpcode Opcode, string Mnemonic, bool HasDestination, int MinSources, int MaxSources, ShaderOpFamily Family)
{
    /// <summary>The one source of most instructions.</summary>
    private const int One = 1;

    /// <summary>Two sources.</summary>
    private const int Two = 2;

    /// <summary>Three sources.</summary>
    private const int Three = 3;

    /// <summary>Four sources.</summary>
    private const int Four = 4;

    /// <summary>The instruction table, in no particular order.</summary>
    private static readonly ShaderOpcodeInfo[] Table =
    [
        new(ShaderOpcode.Nop, "nop", false, 0, 0, ShaderOpFamily.None),
        new(ShaderOpcode.Mov, "mov", true, One, One, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Add, "add", true, Two, Two, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Sub, "sub", true, Two, Two, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Mad, "mad", true, Three, Three, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Mul, "mul", true, Two, Two, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Rcp, "rcp", true, One, One, ShaderOpFamily.Scalar),
        new(ShaderOpcode.Rsq, "rsq", true, One, One, ShaderOpFamily.Scalar),
        new(ShaderOpcode.Dp3, "dp3", true, Two, Two, ShaderOpFamily.Vector),
        new(ShaderOpcode.Dp4, "dp4", true, Two, Two, ShaderOpFamily.Vector),
        new(ShaderOpcode.Min, "min", true, Two, Two, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Max, "max", true, Two, Two, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Slt, "slt", true, Two, Two, ShaderOpFamily.Select),
        new(ShaderOpcode.Sge, "sge", true, Two, Two, ShaderOpFamily.Select),
        new(ShaderOpcode.Exp, "exp", true, One, One, ShaderOpFamily.Scalar),
        new(ShaderOpcode.Log, "log", true, One, One, ShaderOpFamily.Scalar),
        new(ShaderOpcode.Lit, "lit", true, One, One, ShaderOpFamily.Lighting),
        new(ShaderOpcode.Dst, "dst", true, Two, Two, ShaderOpFamily.Lighting),
        new(ShaderOpcode.Lrp, "lrp", true, Three, Three, ShaderOpFamily.Select),
        new(ShaderOpcode.Frc, "frc", true, One, One, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.M4x4, "m4x4", true, Two, Two, ShaderOpFamily.Matrix),
        new(ShaderOpcode.M4x3, "m4x3", true, Two, Two, ShaderOpFamily.Matrix),
        new(ShaderOpcode.M3x4, "m3x4", true, Two, Two, ShaderOpFamily.Matrix),
        new(ShaderOpcode.M3x3, "m3x3", true, Two, Two, ShaderOpFamily.Matrix),
        new(ShaderOpcode.M3x2, "m3x2", true, Two, Two, ShaderOpFamily.Matrix),
        new(ShaderOpcode.Call, "call", false, One, One, ShaderOpFamily.Call),
        new(ShaderOpcode.Callnz, "callnz", false, Two, Two, ShaderOpFamily.Call),
        new(ShaderOpcode.Loop, "loop", false, Two, Two, ShaderOpFamily.Loop),
        new(ShaderOpcode.Ret, "ret", false, 0, 0, ShaderOpFamily.Call),
        new(ShaderOpcode.Endloop, "endloop", false, 0, 0, ShaderOpFamily.Loop),
        new(ShaderOpcode.Label, "label", false, One, One, ShaderOpFamily.None),
        new(ShaderOpcode.Dcl, "dcl", true, 0, 0, ShaderOpFamily.None),
        new(ShaderOpcode.Pow, "pow", true, Two, Two, ShaderOpFamily.Scalar),
        new(ShaderOpcode.Crs, "crs", true, Two, Two, ShaderOpFamily.Vector),
        new(ShaderOpcode.Sgn, "sgn", true, One, Three, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Abs, "abs", true, One, One, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Nrm, "nrm", true, One, One, ShaderOpFamily.Vector),
        new(ShaderOpcode.Sincos, "sincos", true, One, Three, ShaderOpFamily.Scalar),
        new(ShaderOpcode.Rep, "rep", false, One, One, ShaderOpFamily.Loop),
        new(ShaderOpcode.Endrep, "endrep", false, 0, 0, ShaderOpFamily.Loop),
        new(ShaderOpcode.If, "if", false, One, One, ShaderOpFamily.Branch),
        new(ShaderOpcode.Ifc, "if", false, Two, Two, ShaderOpFamily.Branch),
        new(ShaderOpcode.Else, "else", false, 0, 0, ShaderOpFamily.Branch),
        new(ShaderOpcode.Endif, "endif", false, 0, 0, ShaderOpFamily.Branch),
        new(ShaderOpcode.Break, "break", false, 0, 0, ShaderOpFamily.Loop),
        new(ShaderOpcode.Breakc, "break", false, Two, Two, ShaderOpFamily.Loop),
        new(ShaderOpcode.Breakp, "breakp", false, One, One, ShaderOpFamily.Loop),
        new(ShaderOpcode.Defb, "defb", true, 0, 0, ShaderOpFamily.None),
        new(ShaderOpcode.Defi, "defi", true, 0, 0, ShaderOpFamily.None),
        new(ShaderOpcode.Texkill, "texkill", true, 0, 0, ShaderOpFamily.Texture),
        new(ShaderOpcode.Texld, "texld", true, Two, Two, ShaderOpFamily.Texture),
        new(ShaderOpcode.Cnd, "cnd", true, Three, Three, ShaderOpFamily.Select),
        new(ShaderOpcode.Def, "def", true, 0, 0, ShaderOpFamily.None),
        new(ShaderOpcode.Cmp, "cmp", true, Three, Three, ShaderOpFamily.Select),
        new(ShaderOpcode.Dp2add, "dp2add", true, Three, Three, ShaderOpFamily.Vector),
        new(ShaderOpcode.Dsx, "dsx", true, One, One, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Dsy, "dsy", true, One, One, ShaderOpFamily.Arithmetic),
        new(ShaderOpcode.Texldd, "texldd", true, Four, Four, ShaderOpFamily.Texture),
        new(ShaderOpcode.Texldl, "texldl", true, Two, Two, ShaderOpFamily.Texture),
        new(ShaderOpcode.Setp, "setp", true, Two, Two, ShaderOpFamily.Compare),
    ];

    /// <summary>Finds the description of an opcode.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <param name="info">The description.</param>
    /// <returns>Whether the opcode is supported.</returns>
    internal static bool TryGet(uint opcode, out ShaderOpcodeInfo info)
    {
        foreach (var candidate in Table)
        {
            if ((uint)candidate.Opcode == opcode)
            {
                info = candidate;
                return true;
            }
        }

        info = default;
        return false;
    }

    /// <summary>Finds the description of an assembly mnemonic.</summary>
    /// <param name="mnemonic">The mnemonic without any modifier suffix.</param>
    /// <param name="info">The description of the first opcode that has the mnemonic.</param>
    /// <returns>Whether the mnemonic is known.</returns>
    internal static bool TryGetByMnemonic(string mnemonic, out ShaderOpcodeInfo info)
    {
        foreach (var candidate in Table)
        {
            if (string.Equals(candidate.Mnemonic, mnemonic, StringComparison.Ordinal))
            {
                info = candidate;
                return true;
            }
        }

        info = default;
        return false;
    }

    /// <summary>Gets the interpreter family of an opcode.</summary>
    /// <param name="opcode">The opcode.</param>
    /// <returns>The family.</returns>
    internal static ShaderOpFamily GetFamily(ShaderOpcode opcode) => TryGet((uint)opcode, out var info) ? info.Family : ShaderOpFamily.None;
}
