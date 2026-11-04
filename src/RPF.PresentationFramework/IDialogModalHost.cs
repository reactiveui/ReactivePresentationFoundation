// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally protects a native dialog owner from user close requests during presentation.</summary>
/// <remarks>The lease is dispatcher-affine, supports nesting, and does not change the managed enabled state.</remarks>
public interface IDialogModalHost : IWindowHost
{
    /// <summary>Begins a native dialog-owner modal interval.</summary>
    /// <returns>A lease that ends the interval, or null if the host cannot provide it.</returns>
    IDisposable? EnterDialogModal();
}
