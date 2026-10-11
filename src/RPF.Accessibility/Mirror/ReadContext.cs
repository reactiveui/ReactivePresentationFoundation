// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Accessibility.Mirror;

/// <summary>What a node read needs to know about the node's surroundings.</summary>
/// <param name="ParentX">The parent's left edge, in screen pixels.</param>
/// <param name="ParentY">The parent's top edge, in screen pixels.</param>
/// <param name="OriginX">The screen position of the window coordinate origin, from the left.</param>
/// <param name="OriginY">The screen position of the window coordinate origin, from the top.</param>
[DebuggerDisplay("ReadContext: {ParentX}, {ParentY}")]
internal readonly record struct ReadContext(int ParentX, int ParentY, int OriginX, int OriginY);
