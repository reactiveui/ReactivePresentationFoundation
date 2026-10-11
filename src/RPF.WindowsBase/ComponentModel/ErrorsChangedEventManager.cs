// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace System.ComponentModel;

#nullable disable annotations

/// <summary>Manages weak handlers for the <see cref="INotifyDataErrorInfo.ErrorsChanged"/> event.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "WPF exposes a nonsealed ErrorsChangedEventManager with a private constructor; preserve its exact API shape.")]
public class ErrorsChangedEventManager : WeakEventManager
{
    /// <summary>Initializes a new instance of the <see cref="ErrorsChangedEventManager"/> class.</summary>
    private ErrorsChangedEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static ErrorsChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(ErrorsChangedEventManager);
            var manager = (ErrorsChangedEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a handler to the given source's event.</summary>
    /// <param name="source">The source to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(INotifyDataErrorInfo source, EventHandler<DataErrorsChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler from the given source's event.</summary>
    /// <param name="source">The source to stop observing.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(INotifyDataErrorInfo source, EventHandler<DataErrorsChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates typed storage for the event's handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<DataErrorsChangedEventArgs>();

    /// <summary>Attaches to the source's errors-changed event.</summary>
    /// <param name="source">The source to observe.</param>
    protected override void StartListening(object source)
    {
        var typedSource = (INotifyDataErrorInfo)source;
        typedSource.ErrorsChanged += OnErrorsChanged;
    }

    /// <summary>Detaches from the source's errors-changed event.</summary>
    /// <param name="source">The source to stop observing.</param>
    protected override void StopListening(object source)
    {
        var typedSource = (INotifyDataErrorInfo)source;
        typedSource.ErrorsChanged -= OnErrorsChanged;
    }

    /// <summary>Delivers an errors-changed notification to its weak handlers.</summary>
    /// <param name="sender">The source that raised the event.</param>
    /// <param name="args">The original notification arguments.</param>
    private void OnErrorsChanged(object sender, DataErrorsChangedEventArgs args) => DeliverEvent(sender, args);
}

#nullable restore annotations
