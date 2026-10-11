// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>An image of a GIF file.</summary>
/// <param name="Offset">The position of the image separator.</param>
/// <param name="Control">The graphic control extension that applies to the image, or null.</param>
internal sealed record GifImage(int Offset, GifExtension? Control);
