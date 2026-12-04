// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Platform.MacOS;

/// <summary>The role and the subrole of an element, as the <c>NSAccessibility</c> constants name them.</summary>
/// <param name="Role">The role.</param>
/// <param name="Subrole">The subrole, or null when the role has none.</param>
[DebuggerDisplay("MacAccessibilityRole: {Role}/{Subrole}")]
internal readonly record struct MacAccessibilityRole(string Role, string? Subrole);
