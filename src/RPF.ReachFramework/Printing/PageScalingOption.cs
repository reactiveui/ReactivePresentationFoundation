// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

/// <summary>Names the page scaling options of the Print Schema.</summary>
internal enum PageScalingOption
{
    /// <summary>No scaling option is specified.</summary>
    Unspecified,

    /// <summary>The page is not scaled.</summary>
    None,

    /// <summary>The page is scaled by separate width and height percentages.</summary>
    Custom,

    /// <summary>The page is scaled by one percentage in both directions.</summary>
    CustomSquare,
}
