// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>The modifiers that change a shader instruction result before it is written.</summary>
/// <param name="Saturate">Whether the result is clamped to zero through one.</param>
/// <param name="PartialPrecision">Whether the destination may use reduced precision, which this machine ignores.</param>
/// <param name="Shift">The power of two that scales the result.</param>
internal readonly record struct ShaderDestinationModifiers(bool Saturate, bool PartialPrecision, int Shift);
