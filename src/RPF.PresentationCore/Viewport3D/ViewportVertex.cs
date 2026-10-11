// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Stores a tightly packed native-ready float position, normal and UV tuple.</summary>
/// <param name="X">The position X coordinate.</param>
/// <param name="Y">The position Y coordinate.</param>
/// <param name="Z">The position Z coordinate.</param>
/// <param name="NormalX">The normal X component.</param>
/// <param name="NormalY">The normal Y component.</param>
/// <param name="NormalZ">The normal Z component.</param>
/// <param name="U">The horizontal texture coordinate.</param>
/// <param name="V">The vertical texture coordinate.</param>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly record struct ViewportVertex(float X, float Y, float Z, float NormalX, float NormalY, float NormalZ, float U, float V);
