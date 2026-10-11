// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/HighContrastHelper.cs.
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Tracks the high contrast setting for the ink presenters that registered; a callback holds its presenter weakly and is dropped once the presenter is gone.</summary>
internal static class InkHighContrastHelper
{
    /// <summary>The number of registrations after which dead references are removed.</summary>
    private const int CleanTolerance = 100;

    /// <summary>Guards the list and the count.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The applier that runs on the dispatcher of a callback.</summary>
    private static readonly Action<object> ApplyCallback = static state => Apply((IInkHighContrastCallback)state);

    /// <summary>The registered callbacks.</summary>
    private static readonly List<IInkHighContrastCallback> Callbacks = [];

    /// <summary>The number of registrations since dead references were last removed.</summary>
    private static int _registrations;

    /// <summary>Whether the helper follows the changes of the system palette.</summary>
    private static bool _subscribed;

    /// <summary>Registers a callback; it is dropped once its owner is gone.</summary>
    /// <param name="callback">The callback.</param>
    internal static void RegisterHighContrastCallback(IInkHighContrastCallback callback)
    {
        lock (Gate)
        {
            if (!_subscribed)
            {
                SystemColorPalette.Changed += OnSettingChanged;
                _subscribed = true;
            }

            _registrations++;
            if (_registrations > CleanTolerance)
            {
                RemoveDeadCallbacks();
                _registrations = 0;
            }

            Callbacks.Add(callback);
        }
    }

    /// <summary>Gives every registered callback the current setting, on the dispatcher of the callback.</summary>
    internal static void UpdateHighContrast()
    {
        List<IInkHighContrastCallback> alive;
        lock (Gate)
        {
            RemoveDeadCallbacks();
            alive = [with(Callbacks.Count)];
            for (var i = 0; i < Callbacks.Count; i++)
            {
                alive.Add(Callbacks[i]);
            }
        }

        for (var i = 0; i < alive.Count; i++)
        {
            var callback = alive[i];
            if (callback.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
            {
                _ = dispatcher.BeginInvoke(DispatcherPriority.Background, ApplyCallback, callback);
                continue;
            }

            Apply(callback);
        }
    }

    /// <summary>Applies the setting to a callback.</summary>
    /// <param name="callback">The callback.</param>
    private static void Apply(IInkHighContrastCallback callback)
    {
        if (SystemParameters.HighContrast)
        {
            callback.TurnHighContrastOn(SystemColors.WindowTextColor);
            return;
        }

        callback.TurnHighContrastOff();
    }

    /// <summary>Follows a change of the system palette, which includes the one of the high contrast setting.</summary>
    /// <param name="sender">Null.</param>
    /// <param name="e">The event data.</param>
    private static void OnSettingChanged(object? sender, EventArgs e) => UpdateHighContrast();

    /// <summary>Removes the registrations whose callback was collected; the caller holds the lock.</summary>
    private static void RemoveDeadCallbacks()
    {
        for (var i = Callbacks.Count - 1; i >= 0; i--)
        {
            if (!Callbacks[i].IsAlive)
            {
                Callbacks.RemoveAt(i);
            }
        }
    }
}
