// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation;

/// <summary>Stores a wheel transition in logical browser coordinates.</summary>
/// <param name="Position">The logical position.</param>
/// <param name="Delta">The delta in WPF units, with 120 units per detent.</param>
/// <param name="IsHorizontal">Whether to scroll horizontally.</param>
/// <param name="Modifiers">The held modifiers.</param>
public readonly record struct BrowserWheelEvent(Point Position, int Delta, bool IsHorizontal, ModifierKeys Modifiers);
