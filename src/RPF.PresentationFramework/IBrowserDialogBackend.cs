// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Composes optional owner-thread JavaScript dialog handling.</summary>
public interface IBrowserDialogBackend
{
    /// <summary>Gets or sets the synchronous handler; null acknowledges alerts and cancels confirms and prompts.</summary>
    /// <remarks>The handler must not navigate, pump, evaluate scripts, or dispose its originating browser.</remarks>
    Func<BrowserDialogRequest, BrowserDialogResponse>? DialogHandler { get; set; }
}
