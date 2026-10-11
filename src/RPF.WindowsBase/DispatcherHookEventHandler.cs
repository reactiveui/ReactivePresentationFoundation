// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Represents the method that handles dispatcher processing hook events.</summary>
/// <param name="sender">The source of the event.</param>
/// <param name="e">The event data.</param>
#nullable disable annotations
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The canonical WPF public contract names this delegate DispatcherHookEventHandler.")]
public delegate void DispatcherHookEventHandler(object sender, DispatcherHookEventArgs e);
