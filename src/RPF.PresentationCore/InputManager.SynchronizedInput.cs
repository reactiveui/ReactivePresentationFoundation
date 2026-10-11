// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputManager.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows.Automation;
using MS.Internal;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Holds the synchronized input mode of the input manager, in which an automation client learns where the next input of a type ends up.</summary>
public sealed partial class InputManager
{
    /// <summary>Guards the state of the synchronized input mode.</summary>
    private static readonly object SynchronizedInputLock = new();

    /// <summary>Stores whether the input manager is in synchronized input mode.</summary>
    private static bool _isSynchronizedInput;

    /// <summary>Stores the element that listens for the synchronized input.</summary>
    private static DependencyObject _listeningElement;

    /// <summary>Stores the routed events that the listening element waits for.</summary>
    private static RoutedEvent[] _synchronizedInputEvents;

    /// <summary>Stores the routed events that complete the input that is waited for.</summary>
    private static RoutedEvent[] _pairedSynchronizedInputEvents;

    /// <summary>Stores the input type that the automation client asked for.</summary>
    private static SynchronizedInputType _synchronizedInputType;

    /// <summary>Stores how far the input that is waited for has come.</summary>
    private static SynchronizedInputStates _synchronizedInputState;

    /// <summary>Stores the operation that ends the synchronized input mode after a key down, or null when none is queued.</summary>
    private static Threading.DispatcherOperation _synchronizedInputAsyncClearOperation;

    /// <summary>Gets a value that tells whether input processing is synchronized.</summary>
    internal static bool IsSynchronizedInput => _isSynchronizedInput;

    /// <summary>Gets the routed events that the listening element waits for.</summary>
    internal static RoutedEvent[] SynchronizedInputEvents => _synchronizedInputEvents;

    /// <summary>Gets the routed events that complete the input that is waited for.</summary>
    internal static RoutedEvent[] PairedSynchronizedInputEvents => _pairedSynchronizedInputEvents;

    /// <summary>Gets the input type that the automation client asked for.</summary>
    internal static SynchronizedInputType SynchronizeInputType => _synchronizedInputType;

    /// <summary>Gets the element on which listening started.</summary>
    internal static DependencyObject ListeningElement => _listeningElement;

    /// <summary>Gets or sets how far the input that is waited for has come.</summary>
    internal static SynchronizedInputStates SynchronizedInputState
    {
        get => _synchronizedInputState;
        set => _synchronizedInputState = value;
    }

    /// <summary>Puts the input manager into synchronized input mode.</summary>
    /// <param name="d">The element that listens.</param>
    /// <param name="inputType">The input type to wait for.</param>
    /// <returns>Whether listening started, which it does not when the input manager is in synchronized input mode already.</returns>
    internal static bool StartListeningSynchronizedInput(DependencyObject d, SynchronizedInputType inputType)
    {
        lock (SynchronizedInputLock)
        {
            if (_isSynchronizedInput)
            {
                return false;
            }

            _isSynchronizedInput = true;
            _synchronizedInputState = SynchronizedInputStates.NoOpportunity;
            _listeningElement = d;
            _synchronizedInputType = inputType;
            _synchronizedInputEvents = SynchronizedInputHelper.MapInputTypeToRoutedEvents(inputType);
            _pairedSynchronizedInputEvents = SynchronizedInputHelper.MapInputTypeToRoutedEvents(SynchronizedInputHelper.GetPairedInputType(inputType));
            return true;
        }
    }

    /// <summary>Ends the synchronized input mode.</summary>
    internal static void CancelSynchronizedInput()
    {
        lock (SynchronizedInputLock)
        {
            _isSynchronizedInput = false;
            _synchronizedInputState = SynchronizedInputStates.NoOpportunity;
            _listeningElement = null;
            _synchronizedInputEvents = null;
            _pairedSynchronizedInputEvents = null;
            _ = _synchronizedInputAsyncClearOperation?.Abort();
            _synchronizedInputAsyncClearOperation = null;
        }
    }

    /// <summary>Routes an input event while the input manager is in synchronized input mode: an input of another type is discarded, and the end of the awaited input is reported.</summary>
    /// <param name="input">The input event to route.</param>
    private static void RouteSynchronized(InputEventArgs input)
    {
        var routedEvent = input.RoutedEvent;
        if (SynchronizedInputHelper.IsMappedEvent(routedEvent) &&
            !SynchronizedInputHelper.Contains(_synchronizedInputEvents, routedEvent) &&
            !SynchronizedInputHelper.Contains(_pairedSynchronizedInputEvents, routedEvent))
        {
            EndSynchronizedInput(routedEvent, true);
            return;
        }

        if (!Route(input) || !SynchronizedInputHelper.IsListening(_listeningElement, routedEvent))
        {
            return;
        }

        EndSynchronizedInput(routedEvent, false);
    }

    /// <summary>Reports the end of the awaited input and leaves the synchronized input mode, after the text input that follows a key down.</summary>
    /// <param name="routedEvent">The routed event that ends the input.</param>
    /// <param name="discarded">Whether the input is discarded rather than awaited.</param>
    private static void EndSynchronizedInput(RoutedEvent routedEvent, bool discarded)
    {
        var continues = discarded ? SynchronizedInputHelper.ShouldContinueListening(routedEvent) : SynchronizedInputHelper.ShouldContinueAfterAwaited(routedEvent);
        if (!continues)
        {
            FinishSynchronizedInput(discarded);
            return;
        }

        if (_synchronizedInputAsyncClearOperation is not null)
        {
            return;
        }

        _synchronizedInputAsyncClearOperation = Current.Dispatcher.BeginInvoke(
            discarded ? static () => FinishSynchronizedInput(true) : static () => FinishSynchronizedInput(false),
            Threading.DispatcherPriority.Background);
    }

    /// <summary>Reports how the awaited input ended and leaves the synchronized input mode.</summary>
    /// <param name="discarded">Whether the input is discarded rather than awaited.</param>
    private static void FinishSynchronizedInput(bool discarded)
    {
        if (discarded)
        {
            _synchronizedInputState = SynchronizedInputStates.Discarded;
        }

        SynchronizedInputHelper.RaiseAutomationEvents();
        CancelSynchronizedInput();
    }
}

#nullable restore annotations
