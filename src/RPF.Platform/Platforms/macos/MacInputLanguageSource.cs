// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Reports the keyboard input sources of macOS as input languages, switches between them and tells when the selected source or the set of enabled sources changes.</summary>
internal sealed class MacInputLanguageSource
{
    /// <summary>The handlers of the changed event.</summary>
    private EventHandler? _changed;

    /// <summary>The observers of the notifications of the system, or null while nobody listens.</summary>
    private List<NSObject>? _observers;

    /// <summary>Occurs when the selected input source or the set of enabled input sources changed; it is raised on the thread of the main run loop.</summary>
    internal event EventHandler? Changed
    {
        add
        {
            _changed += value;
            Observe();
        }

        remove
        {
            _changed -= value;
            StopObservingWhenUnused();
        }
    }

    /// <summary>Gets the language of the selected input source.</summary>
    /// <returns>The culture; the current culture when the system names no known language.</returns>
    internal static CultureInfo GetCurrent() => MacInputLanguages.FromTags(MacTextInputSources.CurrentLanguages()) ?? CultureInfo.CurrentCulture;

    /// <summary>Lists the languages of the enabled input sources.</summary>
    /// <returns>The languages, each once; the current culture when there is none.</returns>
    internal static IReadOnlyList<CultureInfo> GetList()
    {
        using var sources = MacTextInputSources.EnabledKeyboardSources();
        return MacInputLanguages.BuildList(CulturesOf(sources), CultureInfo.CurrentCulture);
    }

    /// <summary>Selects the input source that types a language.</summary>
    /// <param name="language">The language.</param>
    /// <returns>Whether an enabled input source types the language and the system selected it.</returns>
    internal static bool TrySelect(CultureInfo language)
    {
        ArgumentNullException.ThrowIfNull(language);
        using var sources = MacTextInputSources.EnabledKeyboardSources();
        var index = MacInputLanguages.IndexOf(CulturesOf(sources), language);
        return index >= 0 && sources.Select(index);
    }

    /// <summary>Converts the language tags of each source to the culture of the source.</summary>
    /// <param name="sources">The enabled input sources.</param>
    /// <returns>The cultures in the order of the sources; null for a source without a known language.</returns>
    private static CultureInfo?[] CulturesOf(MacTextInputSources.SourceList sources)
    {
        var cultures = new CultureInfo?[sources.Count];
        for (var index = 0; index < cultures.Length; index++)
        {
            cultures[index] = MacInputLanguages.FromTags(sources.LanguagesAt(index));
        }

        return cultures;
    }

    /// <summary>Starts listening to the notifications of the system, once.</summary>
    private void Observe()
    {
        if (_observers is not null)
        {
            return;
        }

        List<NSObject> observers = [];
        Observe(observers, MacTextInputSources.SelectedChangedName);
        Observe(observers, MacTextInputSources.EnabledChangedName);
        _observers = observers;
    }

    /// <summary>Starts listening to one notification of the system.</summary>
    /// <param name="observers">The observers started so far.</param>
    /// <param name="constantName">The name of the constant that holds the name of the notification.</param>
    private void Observe(List<NSObject> observers, string constantName)
    {
        if (MacTextInputSources.StringConstant(constantName) is not { } notification)
        {
            return;
        }

        observers.Add(NSDistributedNotificationCenter.DefaultCenter.AddObserver(new(notification), OnNotification));
    }

    /// <summary>Stops listening to the notifications of the system when no handler is left.</summary>
    private void StopObservingWhenUnused()
    {
        if (_changed is not null || _observers is null)
        {
            return;
        }

        foreach (var observer in _observers)
        {
            NSDistributedNotificationCenter.DefaultCenter.RemoveObserver(observer);
        }

        _observers = null;
    }

    /// <summary>Raises the changed event for a notification of the system.</summary>
    /// <param name="notification">The notification.</param>
    private void OnNotification(NSNotification notification) => _changed?.Invoke(this, EventArgs.Empty);
}
