// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The state of a font file when it was read: a replaced, rewritten or resized file has another stamp.</summary>
/// <param name="LastWriteTicks">The UTC ticks of the last write, taken before the file was opened.</param>
/// <param name="Length">The length of the file in bytes.</param>
internal readonly record struct FontFileStamp(long LastWriteTicks, long Length);
