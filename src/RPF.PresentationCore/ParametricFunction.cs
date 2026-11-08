// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The function numbers defined by the ICC parametric curve type.</summary>
internal enum ParametricFunction
{
    /// <summary>A power function.</summary>
    Power,
    /// <summary>A power function with an offset and zero lower branch.</summary>
    OffsetPower,
    /// <summary>A power function with an offset and constant lower branch.</summary>
    ShiftedPower,
    /// <summary>A power function with a linear lower branch.</summary>
    LinearPower,
    /// <summary>A shifted power function with a shifted linear lower branch.</summary>
    ShiftedLinearPower,
}
