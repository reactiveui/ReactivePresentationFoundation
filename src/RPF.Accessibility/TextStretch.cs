// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Accessibility;

/// <summary>A stretch of text, as offsets in UTF-16 code units.</summary>
/// <param name="Start">The offset of the first character.</param>
/// <param name="End">The offset just after the last character.</param>
[DebuggerDisplay("TextStretch: {Start}..{End}")]
internal readonly record struct TextStretch(int Start, int End);
