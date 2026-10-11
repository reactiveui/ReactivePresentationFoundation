// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Composes optional JavaScript dialog presentation.</content>
public sealed partial class ServoBrowserBackend : RPF.Presentation.IBrowserDialogBackend
{
    /// <inheritdoc/>
    public Func<RPF.Presentation.BrowserDialogRequest, RPF.Presentation.BrowserDialogResponse>? DialogHandler
    {
        get
        {
            VerifyAccess();
            return _session.DialogHandler;
        }

        set
        {
            VerifyAccess();
            _session.DialogHandler = value;
        }
    }
}
