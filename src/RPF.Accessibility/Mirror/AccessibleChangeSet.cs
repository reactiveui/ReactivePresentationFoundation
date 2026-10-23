// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Accessibility.Mirror;

/// <summary>What a refresh found different, with the old values an event needs.</summary>
/// <param name="Kinds">The kinds of change.</param>
/// <param name="OldStates">The state set before the refresh.</param>
/// <param name="OldText">The text before the refresh.</param>
/// <param name="OldCaret">The caret offset before the refresh.</param>
[DebuggerDisplay("AccessibleChangeSet: {Kinds}")]
internal readonly record struct AccessibleChangeSet(AccessibleChangeKinds Kinds, AccessibleStates OldStates, string? OldText, int OldCaret);
