// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <content>Composes optional script-dialog presentation.</content>
internal sealed partial class BrowserFrontend
{
    /// <summary>Prevents lifetime or navigation mutation during a dialog response.</summary>
    private bool _presentingDialog;

    /// <summary>Gets whether a synchronous script-dialog response is pending.</summary>
    internal bool IsPresentingDialog => _presentingDialog;

    /// <summary>Sets the handler after checking frontend ownership and lifetime.</summary>
    /// <param name = "handler">The owner-thread handler, or null for safe defaults.</param>
    internal void SetDialogHandler(Func<BrowserDialogRequest, BrowserDialogResponse>? handler)
    {
        var backend = GetBackend() as IBrowserDialogBackend ?? throw new NotSupportedException("The browser backend does not support script dialogs.");
        backend.DialogHandler = handler is null ? null : request =>
        {
            Verify();
            using var lifetime = RPF.Threading.DispatcherLifetime.PreventShutdown(_owner.Dispatcher);
            _presentingDialog = true;
            try
            {
                return handler(request);
            }
            finally
            {
                _presentingDialog = false;
            }
        };
    }

    /// <summary>Rejects operations before they mutate frontend lifetime or navigation.</summary>
    private void VerifyNotPresentingDialog()
    {
        if (!_presentingDialog)
        {
            return;
        }

        throw new InvalidOperationException("The browser is presenting a script dialog.");
    }
}
