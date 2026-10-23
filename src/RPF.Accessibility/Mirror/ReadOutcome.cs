// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Automation.Peers;

namespace RPF.Accessibility.Mirror;

/// <summary>What a node read found out beyond the node data itself.</summary>
/// <param name="AbsoluteX">The node's left edge in screen pixels.</param>
/// <param name="AbsoluteY">The node's top edge in screen pixels.</param>
/// <param name="Labeler">The peer that labels the node, or null.</param>
[DebuggerDisplay("ReadOutcome: {AbsoluteX}, {AbsoluteY}")]
internal readonly record struct ReadOutcome(int AbsoluteX, int AbsoluteY, AutomationPeer? Labeler);
