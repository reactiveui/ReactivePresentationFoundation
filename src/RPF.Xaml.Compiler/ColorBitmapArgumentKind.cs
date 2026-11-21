// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Identifies the supported color-bitmap constructor argument routes.</summary>
internal enum ColorBitmapArgumentKind
{
    /// <summary>A literal argument.</summary>
    Literal,

    /// <summary>A static resource lookup.</summary>
    Resource,

    /// <summary>A directly referenced static member.</summary>
    StaticMember,
}
