// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>One visible instance resolved to the resources a frame draws it with.</summary>
/// <param name="Mesh">The mesh.</param>
/// <param name="Front">The material for front faces.</param>
/// <param name="Back">The material for back faces.</param>
/// <param name="Instance">The placement.</param>
internal readonly record struct DrawItem(MeshResource Mesh, MaterialValues Front, MaterialValues Back, SceneInstance Instance);
