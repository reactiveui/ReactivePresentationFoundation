// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes a mechanism by which a line box is determined for each line.</summary>
public enum LineStackingStrategy
{
    /// <summary>The stack height is determined by the block element line-height property value.</summary>
    BlockLineHeight = 0,

    /// <summary>The stack height is the smallest value that containing all the inline elements on that line when those elements are properly aligned.</summary>
    MaxHeight = 1,
}
