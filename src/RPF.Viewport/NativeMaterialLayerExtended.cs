// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport;

/// <summary>Adds an independent brush to the unchanged version-one layer record.</summary>
/// <param name="Layer">The original version-one layer.</param>
/// <param name="Brush">The linear-light brush color.</param>
[StructLayout(LayoutKind.Sequential, Pack = NativeAbi.Alignment)]
internal readonly record struct NativeMaterialLayerExtended(NativeMaterialLayer Layer, NativeColor Brush);
