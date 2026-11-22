// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The kind of constant register that a shader effect property is stored in.</summary>
internal enum ShaderConstantKind
{
    /// <summary>The property type cannot be stored in a register.</summary>
    None = 0,

    /// <summary>A float register of four components.</summary>
    Float,

    /// <summary>An integer register of four components, which shader model three has.</summary>
    Int,

    /// <summary>A boolean register, which shader model three has.</summary>
    Bool,
}
