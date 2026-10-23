// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Converts the native matrix record to the row-major arrays the math works on.</summary>
internal static class MatrixConversion
{
    /// <summary>Flattens a matrix record row by row.</summary>
    /// <param name="matrix">The record.</param>
    /// <returns>Sixteen doubles, row-major.</returns>
    internal static double[] ToRowMajor(NativeMatrix matrix) =>
    [
        matrix.M11, matrix.M12, matrix.M13, matrix.M14,
        matrix.M21, matrix.M22, matrix.M23, matrix.M24,
        matrix.M31, matrix.M32, matrix.M33, matrix.M34,
        matrix.OffsetX, matrix.OffsetY, matrix.OffsetZ, matrix.M44,
    ];
}
