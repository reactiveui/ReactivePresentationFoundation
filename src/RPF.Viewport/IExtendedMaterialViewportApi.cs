// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport;

/// <summary>Opt-in managed extension for material layers with independent brush colors.</summary>
internal interface IExtendedMaterialViewportApi
{
    /// <summary>Uploads an extended material record on the actor thread.</summary>
    /// <param name="context">The context.</param>
    /// <param name="descriptor">The material descriptor with extended layer stride.</param>
    /// <param name="handle">The resulting resource handle.</param>
    /// <returns>The viewport status.</returns>
    int UploadMaterialExtended(ulong context, ref NativeMaterial descriptor, out ulong handle);
}
