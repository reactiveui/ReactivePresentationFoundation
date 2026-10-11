// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>What the value of an accessible element holds.</summary>
internal enum MacValueKind
{
    /// <summary>The element has no value.</summary>
    None = 0,

    /// <summary>The value is a string.</summary>
    Text = 1,

    /// <summary>The value is a number.</summary>
    Number = 2,
}
