// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary> Describes how to distribute space in columnated flow content. </summary>
public enum ColumnSpaceDistribution
{
    /// <summary> Space is distributed before the first column. </summary>
    Left = 0,

    /// <summary> Space is distributed after the last column. </summary>
    Right = 1,

    /// <summary> Space is distributed evenly between all columns. </summary>
    Between = 2,
}
