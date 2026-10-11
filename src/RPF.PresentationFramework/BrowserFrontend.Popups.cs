// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <content>Composes optional native popup policy and independently adopted browser frontends.</content>
internal sealed partial class BrowserFrontend
{
    /// <summary>Sets the engine's policy for subsequent child window requests.</summary>
    /// <param name="allow">Whether the engine may accept new child views.</param>
    internal void SetNewWindowPolicy(bool allow) => GetPopupBackend().AllowNewWindows = allow;

    /// <summary>Returns the engine closure state observed during pumping.</summary>
    /// <returns>Whether the engine has closed this view.</returns>
    internal bool GetClosedState() => GetPopupBackend().IsClosed;

    /// <summary>Returns the current engine closure state followed by owner-thread changes.</summary>
    /// <returns>The engine closure stream.</returns>
    internal IObservable<bool> ObserveClosure() => GetPopupBackend().ClosedStates;

    /// <summary>Adopts a native child without starting a replacement navigation.</summary>
    /// <param name="width">The physical viewport width.</param>
    /// <param name="height">The physical viewport height.</param>
    /// <param name="child">Receives the child frontend.</param>
    /// <returns>Whether a native child was pending.</returns>
    internal bool TryTakePopup(int width, int height, [NotNullWhen(true)] out WebBrowser? child)
    {
        if (!GetPopupBackend().TryTakePopup(width, height, out var backend))
        {
            child = null;
            return false;
        }

        child = CreatePopupBrowser(backend);
        return true;
    }

    /// <summary>Creates a frontend while preserving ownership and any failed cleanup.</summary>
    /// <param name="backend">The transferred native child backend.</param>
    /// <returns>The initialized child browser.</returns>
    private static WebBrowser CreatePopupBrowser(IBrowserBackend backend)
    {
        WebBrowser? browser = null;
        try
        {
            browser = new();
            browser.Frontend.Attach(backend);
            return browser;
        }
        catch (Exception adoptionFailure)
        {
            try
            {
                if (browser is null)
                {
                    backend.Dispose();
                }
                else
                {
                    browser.Frontend.ReleaseFailedPopup(backend);
                }
            }
            catch (Exception cleanupFailure)
            {
                throw new AggregateException("Popup frontend creation and cleanup failed.", adoptionFailure, cleanupFailure);
            }

            throw;
        }
    }

    /// <summary>Obtains the optional popup capability after verifying frontend lifetime and thread access.</summary>
    /// <returns>The configured popup capability.</returns>
    private IBrowserPopupBackend GetPopupBackend() => GetBackend() as IBrowserPopupBackend ??
        throw new NotSupportedException("The browser backend does not support popup adoption or engine closure state.");

    /// <summary>Releases a transferred child after an incomplete frontend attachment.</summary>
    /// <param name="backend">The child backend whose ownership must be released.</param>
    private void ReleaseFailedPopup(IBrowserBackend backend)
    {
        _owner.VerifyAccess();
        _ = Interlocked.Exchange(ref _disposed, 1);
        var registry = BrowserRuntimeRegistry.For(_owner.Dispatcher);
        registry.Unregister(this);
        List<Exception>? failures = null;
        if (ReferenceEquals(_backend, backend))
        {
            _backend = null;
            try
            {
                backend.Navigating -= OnNavigating;
                backend.Navigated -= OnNavigated;
                backend.LoadCompleted -= OnLoadCompleted;
                backend.FrameChanged -= OnFrameChanged;
            }
            catch (Exception exception)
            {
                failures = [exception];
            }
        }

        try
        {
            backend.Dispose();
        }
        catch (Exception exception)
        {
            registry.ReportDisposalFailure(RuntimeLifetime);
            (failures ??= []).Add(exception);
        }

        RuntimeLifetime = null;
        if (failures is null)
        {
            return;
        }

        throw new AggregateException("Popup frontend cleanup failed.", failures);
    }
}
