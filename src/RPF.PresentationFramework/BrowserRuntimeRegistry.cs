// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns initialized browser views on a presentation dispatcher.</summary>
internal sealed class BrowserRuntimeRegistry
{
    /// <summary>Stores dispatcher-owned registries.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Threading.Dispatcher, BrowserRuntimeRegistry> Registries = new();

    /// <summary>Retains initialized views until owner cleanup.</summary>
    private readonly List<BrowserFrontend> _views = [];

    /// <summary>Retains shared runtime capabilities without retaining released views.</summary>
    private readonly Dictionary<object, IBrowserRuntimeLifetime> _runtimes = [];

    /// <summary>Tracks runtimes whose native views could not be released.</summary>
    private readonly HashSet<object> _failedRuntimes = [];

    /// <summary>Retains disposal failures for the fallible application shutdown boundary.</summary>
    private readonly List<Exception> _cleanupFailures = [];

    /// <summary>Stores the stable frame snapshot.</summary>
    private BrowserFrontend[] _snapshot = [];

    /// <summary>Tracks snapshot invalidation.</summary>
    private bool _changed;

    /// <summary>Guards final shutdown and reentrant cleanup.</summary>
    private bool _shutdown;

    /// <summary>Gets whether an embedded browser still needs periodic pumping.</summary>
    internal bool RequiresPolling => _views.Count != 0;

    /// <summary>Gets whether any initialized view is presenting a synchronous dialog.</summary>
    internal bool HasPresentingDialogs
    {
        get
        {
            foreach (var frontend in Snapshot())
            {
                if (frontend.IsPresentingDialog)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Gets the registry belonging to an owner dispatcher.</summary>
    /// <param name="dispatcher">The presentation owner.</param>
    /// <returns>The dispatcher registry.</returns>
    internal static BrowserRuntimeRegistry For(System.Windows.Threading.Dispatcher dispatcher)
    {
        dispatcher.VerifyAccess();
        return Registries.GetValue(dispatcher, static _ => new());
    }

    /// <summary>Retains a fully initialized browser frontend.</summary>
    /// <param name="frontend">The initialized view.</param>
    internal void Register(BrowserFrontend frontend)
    {
        ObjectDisposedException.ThrowIf(_shutdown, this);
        if (frontend.RuntimeLifetime is { } runtime)
        {
            _ = _runtimes.TryAdd(runtime.Identity, runtime);
        }

        _views.Add(frontend);
        _changed = true;
    }

    /// <summary>Releases explicit frontend ownership.</summary>
    /// <param name="frontend">The released view.</param>
    internal void Unregister(BrowserFrontend frontend)
    {
        if (!_views.Remove(frontend))
        {
            return;
        }

        _snapshot = [];
        _changed = true;
    }

    /// <summary>Progresses a stable set while callbacks mutate the registry.</summary>
    internal void Pump()
    {
        foreach (var frontend in Snapshot())
        {
            if (!frontend.IsDisposed)
            {
                if (frontend.OwnerWindow is null)
                {
                    frontend.CaptureOwnerWindow();
                }

                frontend.Pump();
            }
        }
    }

    /// <summary>Releases all views retained by an accepted window close.</summary>
    /// <param name="window">The closed owner.</param>
    internal void CloseWindow(Window window) => DisposeViews(window);

    /// <summary>Rejects lifetime changes that would release a browser presenting a dialog.</summary>
    /// <param name="window">The closing window, or null to check every initialized browser.</param>
    internal void VerifyNoPresentingDialogs(Window? window)
    {
        foreach (var frontend in Snapshot())
        {
            if (!frontend.IsPresentingDialog)
            {
                continue;
            }

            if (window is null)
            {
                throw new InvalidOperationException("A browser is presenting a script dialog.");
            }

            frontend.CaptureOwnerWindow();
            for (var owner = frontend.OwnerWindow; owner is not null; owner = owner.Owner)
            {
                if (ReferenceEquals(window, owner))
                {
                    throw new InvalidOperationException("A browser is presenting a script dialog.");
                }
            }
        }
    }

    /// <summary>Releases all initialized views, including unattached browsers.</summary>
    internal void Shutdown()
    {
        if (_shutdown)
        {
            return;
        }

        VerifyNoPresentingDialogs(null);
        _shutdown = true;
        DisposeViews(null);
        List<Exception> failures = [.. _cleanupFailures];
        _cleanupFailures.Clear();

        foreach (var pair in _runtimes)
        {
            if (_failedRuntimes.Contains(pair.Key))
            {
                continue;
            }

            try
            {
                pair.Value.Shutdown();
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        _runtimes.Clear();
        _failedRuntimes.Clear();
        if (failures.Count == 0)
        {
            return;
        }

        throw new AggregateException("Browser runtime cleanup failed.", failures);
    }

    /// <summary>Prevents final native shutdown when a view may still be alive.</summary>
    /// <param name="runtime">The view's shared runtime.</param>
    internal void ReportDisposalFailure(IBrowserRuntimeLifetime? runtime)
    {
        if (runtime is null)
        {
            return;
        }

        _ = _failedRuntimes.Add(runtime.Identity);
    }

    /// <summary>Records nonthrowing disposal failures for application shutdown to report.</summary>
    /// <param name="failures">The errors collected while attempting every cleanup step.</param>
    internal void RecordCleanupFailures(List<Exception> failures) => _cleanupFailures.AddRange(failures);

    /// <summary>Obtains a cached immutable enumeration snapshot.</summary>
    /// <returns>The registered views.</returns>
    private BrowserFrontend[] Snapshot()
    {
        if (_changed)
        {
            _snapshot = _views.ToArray();
            _changed = false;
        }

        return _snapshot;
    }

    /// <summary>Completes every matching view cleanup before reporting errors.</summary>
    /// <param name="window">The owner, or null for every view.</param>
    private void DisposeViews(Window? window)
    {
        foreach (var frontend in Snapshot())
        {
            if (frontend.IsDisposed)
            {
                continue;
            }

            if (frontend.OwnerWindow is null)
            {
                frontend.CaptureOwnerWindow();
            }

            if (window is not null && !ReferenceEquals(window, frontend.OwnerWindow))
            {
                continue;
            }

            frontend.Dispose();
        }
    }
}
