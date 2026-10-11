// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Stores a pointer transition in logical browser coordinates.</summary>
/// <param name="Action">The transition.</param>
/// <param name="Position">The logical position.</param>
/// <param name="Modifiers">The held modifiers.</param>
/// <param name="Button">The DOM button: zero primary, one auxiliary, two secondary, three back, or four forward.</param>
public readonly record struct BrowserPointerEvent(BrowserPointerAction Action, Point Position, ModifierKeys Modifiers, int Button = 0);
