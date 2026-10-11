// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Windows.Threading;

namespace RPF.Platform;

/// <summary>Gives the input language manager of a thread the keyboard layouts of the platform and tells it when the layout changes.</summary>
internal sealed class PlatformInputLanguageSource : IInputLanguageSource
{
    /// <summary>The platform.</summary>
    private readonly INativeInputLanguageBackend _backend;

    /// <summary>The dispatcher of the thread the source belongs to, on which the manager is told.</summary>
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>The language the manager was last told about.</summary>
    private CultureInfo _reported;

    /// <summary>Initializes a new instance of the <see cref="PlatformInputLanguageSource"/> class for the calling thread.</summary>
    /// <param name="backend">The platform.</param>
    internal PlatformInputLanguageSource(INativeInputLanguageBackend backend)
    {
        _backend = backend;
        _reported = backend.GetCurrentInputLanguage();
    }

    /// <inheritdoc/>
    public CultureInfo CurrentInputLanguage
    {
        get => _backend.GetCurrentInputLanguage();
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            // A platform that does not let an application switch the layout keeps it; the manager is told when the user does.
            _ = _backend.TrySetInputLanguage(value);
        }
    }

    /// <inheritdoc/>
    public IEnumerable InputLanguageList => _backend.GetInputLanguages();

    /// <inheritdoc/>
    public void Initialize()
    {
        _reported = _backend.GetCurrentInputLanguage();
        _backend.InputLanguageChanged += OnPlatformChanged;
    }

    /// <inheritdoc/>
    public void Uninitialize() => _backend.InputLanguageChanged -= OnPlatformChanged;

    /// <summary>Takes the change of the platform to the thread of the source.</summary>
    /// <param name="sender">The platform; not used.</param>
    /// <param name="e">The arguments of the event; not used.</param>
    private void OnPlatformChanged(object? sender, EventArgs e)
    {
        if (_dispatcher.HasShutdownStarted)
        {
            return;
        }

        if (_dispatcher.CheckAccess())
        {
            Report();
            return;
        }

        _ = _dispatcher.BeginInvoke(Report);
    }

    /// <summary>Tells the input language manager of the thread that the layout in use changed, when it did.</summary>
    private void Report()
    {
        var current = _backend.GetCurrentInputLanguage();
        var previous = _reported;
        if (current.Equals(previous))
        {
            return;
        }

        _reported = current;
        var manager = InputLanguageManager.Current;
        _ = manager.ReportInputLanguageChanging(current, previous);
        manager.ReportInputLanguageChanged(current, previous);
    }
}
