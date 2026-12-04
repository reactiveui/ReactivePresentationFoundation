// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The Direct3D 9 register types a pixel shader can name.</summary>
internal enum ShaderRegisterType
{
    /// <summary>A temporary register, r#.</summary>
    Temp = 0,

    /// <summary>An input register, v#.</summary>
    Input = 1,

    /// <summary>A float constant register, c#.</summary>
    Const = 2,

    /// <summary>A texture coordinate register, t#.</summary>
    Texture = 3,

    /// <summary>An integer constant register, i#.</summary>
    ConstInt = 7,

    /// <summary>A colour output register, oC#.</summary>
    ColorOut = 8,

    /// <summary>The depth output register, oDepth.</summary>
    DepthOut = 9,

    /// <summary>A sampler register, s#.</summary>
    Sampler = 10,

    /// <summary>A boolean constant register, b#.</summary>
    ConstBool = 14,

    /// <summary>The loop counter register, aL.</summary>
    Loop = 15,

    /// <summary>A miscellaneous register: vPos is index zero and vFace is index one.</summary>
    MiscType = 17,

    /// <summary>A label, l#.</summary>
    Label = 18,

    /// <summary>The predicate register, p0.</summary>
    Predicate = 19,
}
