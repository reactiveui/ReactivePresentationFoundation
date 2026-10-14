// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Stores a physical key transition.</summary>
/// <param name="Key">The key identity.</param>
/// <param name="Modifiers">The held modifiers.</param>
/// <param name="IsPressed">Whether the key is pressed.</param>
/// <param name="IsRepeat">Whether the press repeats.</param>
public readonly record struct BrowserKeyEvent(Key Key, ModifierKeys Modifiers, bool IsPressed, bool IsRepeat)
{
    /// <summary>Gets the layout-resolved DOM key supplied by the platform, when available.</summary>
    public string? LogicalKey { get; init; }
}
