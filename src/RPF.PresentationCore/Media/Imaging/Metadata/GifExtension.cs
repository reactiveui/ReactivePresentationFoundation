// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>An extension block of a GIF file.</summary>
/// <param name="Label">The extension label.</param>
/// <param name="Offset">The position of the introducer.</param>
/// <param name="End">The position after the terminator.</param>
/// <param name="DataLength">The total size of the data sub-blocks.</param>
internal sealed record GifExtension(byte Label, int Offset, int End, int DataLength);
