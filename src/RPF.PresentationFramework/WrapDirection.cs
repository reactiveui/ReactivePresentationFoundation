// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the allowable directions that content can wrap around an object.</summary>
public enum WrapDirection
{
    /// <summary>Content that does not flow around the object.</summary>
    None = 0,

    /// <summary>Content that only flows around the left side of the object.</summary>
    Left = 1,

    /// <summary>Content that only flows around the right side of the object.</summary>
    Right = 2,

    /// <summary>Content that flows around both sides of the object.</summary>
    Both = 3,
}
