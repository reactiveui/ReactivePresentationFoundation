// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/SynchronizedInputHelper.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows;

namespace MS.Internal;

/// <summary>Collects the synchronized input handlers that run just before and just after the handlers of one element of an event route.</summary>
internal sealed class SynchronizedInputRoute
{
    /// <summary>Stores the handlers that run before the class and instance handlers of the element.</summary>
    private List<Entry>? _before;

    /// <summary>Stores the handlers that run after the class and instance handlers of the element.</summary>
    private List<Entry>? _after;

    /// <summary>Stores whether handlers are added after the handlers of the element rather than before them.</summary>
    private bool _addAfter;

    /// <summary>Gets whether the route holds no handler.</summary>
    internal bool IsEmpty => _before is null && _after is null;

    /// <summary>Makes the handlers that are added from now on run after the class and instance handlers of the element.</summary>
    internal void BeginAfterPhase() => _addAfter = true;

    /// <summary>Adds a handler to the current phase.</summary>
    /// <param name="target">The object the handler acts for, which is the sender it sees.</param>
    /// <param name="handler">The handler.</param>
    /// <param name="handledEventsToo">Whether the handler also receives events that are handled already.</param>
    internal void Add(object target, RoutedEventHandler handler, bool handledEventsToo)
    {
        Entry entry = new(target, handler, handledEventsToo);
        if (_addAfter)
        {
            (_after ??= []).Add(entry);
            return;
        }

        (_before ??= []).Add(entry);
    }

    /// <summary>Runs the handlers that precede the class and instance handlers of the element.</summary>
    /// <param name="args">The event data.</param>
    internal void InvokeBefore(RoutedEventArgs args) => Invoke(_before, args);

    /// <summary>Runs the handlers that follow the class and instance handlers of the element.</summary>
    /// <param name="args">The event data.</param>
    internal void InvokeAfter(RoutedEventArgs args) => Invoke(_after, args);

    /// <summary>Runs the handlers of one phase.</summary>
    /// <param name="entries">The handlers, or null.</param>
    /// <param name="args">The event data.</param>
    private static void Invoke(List<Entry>? entries, RoutedEventArgs args)
    {
        if (entries is null)
        {
            return;
        }

        foreach (var entry in entries)
        {
            if (!args.Handled || entry.HandledEventsToo)
            {
                entry.Handler(entry.Target, args);
            }
        }
    }

    /// <summary>Stores one handler of the route.</summary>
    /// <param name="Target">The object the handler acts for.</param>
    /// <param name="Handler">The handler.</param>
    /// <param name="HandledEventsToo">Whether the handler also receives events that are handled already.</param>
    private readonly record struct Entry(object Target, RoutedEventHandler Handler, bool HandledEventsToo);
}
