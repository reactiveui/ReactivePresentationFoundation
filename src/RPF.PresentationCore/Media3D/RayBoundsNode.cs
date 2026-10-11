// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Stores a balanced mesh-local triangle hierarchy.</summary>
/// <param name="Bounds">The combined mesh-local bounds.</param>
/// <param name="Start">The first triangle in a leaf range.</param>
/// <param name="Count">The leaf triangle count, or zero for an internal node.</param>
/// <param name="Left">The left child node index, or minus one for a leaf.</param>
/// <param name="Right">The right child node index, or minus one for a leaf.</param>
internal readonly record struct RayBoundsNode(Rect3D Bounds, int Start, int Count, int Left, int Right);
