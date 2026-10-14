// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Stores a linear-light RGBA color.</summary>
/// <param name="R">The linear red channel.</param>
/// <param name="G">The linear green channel.</param>
/// <param name="B">The linear blue channel.</param>
/// <param name="A">The alpha channel.</param>
public readonly record struct ViewportColor(float R, float G, float B, float A);
