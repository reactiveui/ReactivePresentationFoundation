// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Determines behavior after a timeline's active interval.</summary>
public enum FillBehavior
{
    /// <summary>Holds the last value.</summary>
    HoldEnd = 0,

    /// <summary>Restores the base value.</summary>
    Stop = 1,
}
