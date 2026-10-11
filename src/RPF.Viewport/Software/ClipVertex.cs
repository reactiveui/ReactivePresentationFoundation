// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>A vertex after the vertex stage: clip-space position plus the attributes the fragment stage interpolates.</summary>
/// <param name="Clip">The clip-space position.</param>
/// <param name="Position">The world-space position.</param>
/// <param name="Normal">The world-space normal.</param>
/// <param name="Texture">The texture coordinates.</param>
/// <param name="FrontColor">The lit front-face colour.</param>
/// <param name="BackColor">The lit back-face colour.</param>
/// <param name="FrontTextured">The lit front-face response that the sampled image multiplies.</param>
/// <param name="BackTextured">The lit back-face response that the sampled image multiplies.</param>
internal readonly record struct ClipVertex(
    Vector4 Clip,
    Vector3 Position,
    Vector3 Normal,
    Vector2 Texture,
    Vector3 FrontColor = default,
    Vector3 BackColor = default,
    Vector3 FrontTextured = default,
    Vector3 BackTextured = default)
{
    /// <summary>Interpolates every field linearly, which is exact in clip space.</summary>
    /// <param name="from">The vertex at <paramref name="amount"/> zero.</param>
    /// <param name="to">The vertex at <paramref name="amount"/> one.</param>
    /// <param name="amount">The interpolation amount.</param>
    /// <returns>The interpolated vertex.</returns>
    internal static ClipVertex Lerp(in ClipVertex from, in ClipVertex to, float amount) => new(
        Vector4.Lerp(from.Clip, to.Clip, amount),
        Vector3.Lerp(from.Position, to.Position, amount),
        Vector3.Lerp(from.Normal, to.Normal, amount),
        Vector2.Lerp(from.Texture, to.Texture, amount),
        Vector3.Lerp(from.FrontColor, to.FrontColor, amount),
        Vector3.Lerp(from.BackColor, to.BackColor, amount),
        Vector3.Lerp(from.FrontTextured, to.FrontTextured, amount),
        Vector3.Lerp(from.BackTextured, to.BackTextured, amount));
}
