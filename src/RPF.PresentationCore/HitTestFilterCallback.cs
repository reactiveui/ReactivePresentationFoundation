// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Chooses which visual nodes participate in a hit test.</summary>
/// <param name="potentialHitTestTarget">The candidate visual to inspect.</param>
/// <returns>The traversal behavior for the candidate visual.</returns>
public delegate HitTestFilterBehavior HitTestFilterCallback(DependencyObject potentialHitTestTarget);
