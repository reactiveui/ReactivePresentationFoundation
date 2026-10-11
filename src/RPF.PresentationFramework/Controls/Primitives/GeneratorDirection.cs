// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Specifies the direction in which item generation will occur. <c>System.Windows.Controls.Primitives.GeneratorDirection</c> is used by
/// <c>Overload:System.Windows.Controls.Primitives.IItemContainerGenerator.StartAt</c> . </summary>
public enum GeneratorDirection
{
    /// <summary> Specifies to generate items in a forward direction. </summary>
    Forward = 0,

    /// <summary> Specifies to generate items in a backward direction. </summary>
    Backward = 1,
}
