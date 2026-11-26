// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Owns the process-wide GTK dispatcher shared by native presentation services.</summary>
internal static class GtkSharedDispatcher
{
    /// <summary>The process-lifetime worker; GTK initialization is retried by individual operations.</summary>
    private static readonly Lazy<GtkDispatcherService> Service = new(static () => new(
        GtkFileDialog.InitializeSystemColors,
        GtkDialogLoop.PumpCallerWindows));

    /// <summary>Runs non-cancellable initialization or cleanup on the GTK worker.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The GTK operation.</param>
    /// <returns>The operation result.</returns>
    internal static T Invoke<T>(Func<T> callback) => Service.Value.Invoke(callback);

    /// <summary>Runs a GTK operation that can react to caller dispatcher shutdown.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The GTK operation and caller shutdown token.</param>
    /// <returns>The operation result.</returns>
    internal static T Invoke<T>(Func<CancellationToken, T> callback) => Service.Value.Invoke(callback);

    /// <summary>Queues work on the process-wide GTK worker.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The GTK operation.</param>
    /// <returns>The operation task.</returns>
    internal static Task<T> InvokeAsync<T>(Func<T> callback) => Service.Value.InvokeAsync(callback);

    /// <summary>Runs a native modal session using its caller-owned mailbox.</summary>
    /// <typeparam name="T">The operation result.</typeparam>
    /// <param name="callback">The native work belonging to this dialog.</param>
    /// <param name="mailbox">The session caller queue.</param>
    /// <param name="shutdown">The optional owned-dialog shutdown action.</param>
    /// <param name="cancel">Cancels the dialog after caller failure.</param>
    /// <returns>The value after native teardown and caller cleanup.</returns>
    internal static T InvokeSession<T>(Func<T> callback, GtkDialogCallerMailbox mailbox, Action<Task>? shutdown, Action cancel) =>
        Service.Value.InvokeSession(callback, mailbox, shutdown, cancel);
}
