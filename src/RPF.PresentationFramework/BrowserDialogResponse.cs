// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Contains an affirmative answer or cancellation, with optional prompt text.</summary>
/// <param name = "Accepted">Whether the user accepted the dialog.</param>
/// <param name = "Text">The accepted prompt text; null means empty when accepted.</param>
public readonly record struct BrowserDialogResponse(bool Accepted, string? Text = null);
