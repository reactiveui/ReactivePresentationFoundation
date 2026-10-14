// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Restricts scaling independently of the aspect-preserving stretch mode.</summary>
public enum StretchDirection
{
    /// <summary>Permit enlargement only.</summary>
    UpOnly = 0,

    /// <summary>Permit reduction only.</summary>
    DownOnly = 1,

    /// <summary>Permit enlargement and reduction.</summary>
    Both = 2,
}
