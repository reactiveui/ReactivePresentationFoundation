// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Preserves one ordered diffuse, specular or emissive material response.</summary>
/// <param name="Kind">The diffuse, specular or emissive response kind.</param>
/// <param name="TextureId">The texture identity, or zero.</param>
/// <param name="Color">The linear-light response color.</param>
/// <param name="Ambient">The linear-light ambient response.</param>
/// <param name="SpecularPower">The specular exponent.</param>
public readonly record struct ViewportMaterialLayer(uint Kind, ulong TextureId, ViewportColor Color, ViewportColor Ambient, float SpecularPower);
