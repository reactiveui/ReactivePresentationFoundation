// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Opt-in managed extension for material layers that sample an image through the mesh texture coordinates.</summary>
internal interface ITexturedMaterialViewportApi
{
    /// <summary>Uploads a material with image layers on the actor thread.</summary>
    /// <param name="context">The context.</param>
    /// <param name="existing">The handle of the material being replaced, or zero for a new material.</param>
    /// <param name="revision">The independent material revision.</param>
    /// <param name="layers">The ordered layers, the textured ones carrying their image.</param>
    /// <param name="handle">The resulting resource handle.</param>
    /// <returns>The viewport status.</returns>
    int UploadTexturedMaterial(ulong context, ulong existing, ulong revision, ReadOnlyMemory<ViewportMaterialLayer> layers, out ulong handle);
}
