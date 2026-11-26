// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>The lit response of a material at one vertex, split by whether an image multiplies it per pixel.</summary>
/// <param name="Plain">The response of the layers drawn as is.</param>
/// <param name="Textured">The response of the layers whose sampled image multiplies it.</param>
internal readonly record struct ShadedColor(Vector3 Plain, Vector3 Textured);
