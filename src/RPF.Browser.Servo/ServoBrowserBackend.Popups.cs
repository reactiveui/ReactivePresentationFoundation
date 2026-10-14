// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Adapts native popup ownership and engine closure without shutting down the shared runtime.</content>
public sealed partial class ServoBrowserBackend : RPF.Presentation.IBrowserPopupBackend
{
    /// <inheritdoc/>
    public bool AllowNewWindows
    {
        get
        {
            VerifyAccess();
            return _session.AllowNewWindows;
        }

        set
        {
            VerifyAccess();
            _session.AllowNewWindows = value;
        }
    }

    /// <inheritdoc/>
    public bool IsClosed
    {
        get
        {
            VerifyAccess();
            return _session.IsClosed;
        }
    }

    /// <inheritdoc/>
    public IObservable<bool> ClosedStates
    {
        get
        {
            VerifyAccess();
            return _session.ClosedStates;
        }
    }

    /// <inheritdoc/>
    public bool TryTakePopup(int width, int height, [NotNullWhen(true)] out RPF.Presentation.IBrowserBackend? child)
    {
        VerifyAccess();
        if (!_session.TryTakePopup(width, height, out var session))
        {
            child = null;
            return false;
        }

        try
        {
            child = new ServoBrowserBackend(session);
            return true;
        }
        catch (Exception adoptionFailure)
        {
            try
            {
                session.Dispose();
            }
            catch (Exception cleanupFailure)
            {
                throw new AggregateException("Popup backend creation and cleanup failed.", adoptionFailure, cleanupFailure);
            }

            throw;
        }
    }
}
