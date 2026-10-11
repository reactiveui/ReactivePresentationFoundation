// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally suppresses input to a native dialog owner without changing its managed enabled state.</summary>
/// <remarks>The lease is dispatcher-affine and supports nesting. Native close protection is provided separately by <see cref="IDialogModalHost"/>.</remarks>
public interface IDialogInputModalHost : IWindowHost
{
    /// <summary>Begins a dialog-owner input suppression interval.</summary>
    /// <returns>A lease that ends the interval, or null if the host cannot provide it.</returns>
    IDisposable? EnterDialogInputModal();
}
