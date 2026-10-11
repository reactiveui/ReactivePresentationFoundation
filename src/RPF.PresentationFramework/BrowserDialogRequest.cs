// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Contains untrusted page dialog text and its prompt default.</summary>
/// <param name = "Kind">The requested dialog kind.</param>
/// <param name = "Message">The message supplied by web content.</param>
/// <param name = "DefaultValue">The initial prompt text, empty for other kinds.</param>
public sealed record BrowserDialogRequest(BrowserDialogKind Kind, string Message, string DefaultValue);
