// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Groups the shader opcodes by the part of the interpreter that executes them.</summary>
internal enum ShaderOpFamily
{
    /// <summary>Instructions that do nothing at run time: declarations, definitions, labels and nop.</summary>
    None = 0,

    /// <summary>Component-wise arithmetic.</summary>
    Arithmetic,

    /// <summary>Component-wise comparison and selection.</summary>
    Select,

    /// <summary>Comparison that writes the predicate register.</summary>
    Compare,

    /// <summary>Dot products, cross product and normalisation.</summary>
    Vector,

    /// <summary>Scalar functions whose result is replicated.</summary>
    Scalar,

    /// <summary>Matrix products.</summary>
    Matrix,

    /// <summary>Lighting helpers.</summary>
    Lighting,

    /// <summary>Texture sampling and pixel discard.</summary>
    Texture,

    /// <summary>Conditional blocks.</summary>
    Branch,

    /// <summary>Counted loops and loop exits.</summary>
    Loop,

    /// <summary>Subroutine calls and returns.</summary>
    Call,
}
