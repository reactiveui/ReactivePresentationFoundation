// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation;

/// <summary>Stores an immutable scene-instance delta candidate with stable identity.</summary>
/// <param name="Id">The stable instance identity.</param>
/// <param name="Revision">The independent instance revision.</param>
/// <param name="MeshId">The referenced mesh identity.</param>
/// <param name="FrontMaterialId">The front material identity, or zero.</param>
/// <param name="BackMaterialId">The back material identity, or zero.</param>
/// <param name="World">The world transform in WPF row-vector order.</param>
public readonly record struct ViewportInstance(ulong Id, ulong Revision, ulong MeshId, ulong FrontMaterialId, ulong BackMaterialId, Matrix3D World);
