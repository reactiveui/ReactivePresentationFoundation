// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>The outcome of reading the header of an encoded image.</summary>
internal enum ImageHeaderStatus
{
    /// <summary>The header was read.</summary>
    Ready,

    /// <summary>The bytes end inside the header; a longer prefix is needed.</summary>
    NeedMore,

    /// <summary>The container is not one whose header is read here.</summary>
    Unsupported,

    /// <summary>The container is known but its header is damaged.</summary>
    Invalid,
}
