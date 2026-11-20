// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Drives the manipulation events of the elements that enable manipulation from the touch contacts that go down on them.</summary>
internal sealed class ManipulationLogic
{
    /// <summary>Stores the manipulations by the element that is manipulated.</summary>
    private readonly Dictionary<UIElement, ManipulationSession> _sessions = [];

    /// <summary>Begins or joins the manipulation of the element a touch contact went down on.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    /// <param name="timestamp">The time of the touch down.</param>
    internal void Down(HostTouchDevice touch, int timestamp)
    {
        var element = FindElement(touch);
        if (element is null)
        {
            return;
        }

        if (!_sessions.TryGetValue(element, out var session))
        {
            session = Start(element, touch);
            if (session is null)
            {
                return;
            }

            _sessions[element] = session;
        }
        else
        {
            session.Touches.Add(touch);
        }

        touch.NotifyManipulationStarted();
        session.Process(timestamp);
    }

    /// <summary>Updates the manipulation a touch contact belongs to after the contact moved.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    /// <param name="timestamp">The time of the touch move.</param>
    internal void Move(HostTouchDevice touch, int timestamp) => FindSession(touch)?.Process(timestamp);

    /// <summary>Removes a contact that went up from its manipulation, which completes the manipulation when it was the last contact.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    /// <param name="timestamp">The time of the touch up.</param>
    internal void Up(HostTouchDevice touch, int timestamp) => Leave(touch, timestamp, false);

    /// <summary>Removes a contact that was cancelled from its manipulation.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    internal void Cancel(HostTouchDevice touch) => Leave(touch, Environment.TickCount, true);

    /// <summary>Finds the element that manipulation applies to: the first element above the contact that enables it.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    /// <returns>The element, or null when no element enables manipulation.</returns>
    private static UIElement? FindElement(HostTouchDevice touch)
    {
        var chain = MouseGeometry.HoverChain(touch.Target);
        for (var index = 0; index < chain.Count; index++)
        {
            if (chain[index] is UIElement { IsManipulationEnabled: true } element)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Starts the manipulation of an element and raises the starting event.</summary>
    /// <param name="element">The element that is manipulated.</param>
    /// <param name="touch">The first contact of the manipulation.</param>
    /// <returns>The manipulation, or null when a handler cancelled it.</returns>
    private static ManipulationSession? Start(UIElement element, HostTouchDevice touch)
    {
        var session = new ManipulationSession(element, touch);
        var args = new ManipulationStartingEventArgs(touch, element, session.Manipulators)
        {
            RoutedEvent = UIElement.ManipulationStartingEvent,
            Source = element,
        };
        _ = InputManager.Current.ProcessInput(args);
        if (args.IsCancelled)
        {
            return null;
        }

        session.Begin(args);
        return session;
    }

    /// <summary>Finds the manipulation a touch contact belongs to.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    /// <returns>The manipulation, or null.</returns>
    private ManipulationSession? FindSession(HostTouchDevice touch)
    {
        foreach (var session in _sessions.Values)
        {
            if (session.Touches.Contains(touch))
            {
                return session;
            }
        }

        return null;
    }

    /// <summary>Removes a contact from its manipulation and ends the manipulation when no contact is left.</summary>
    /// <param name="touch">The touch device of the contact.</param>
    /// <param name="timestamp">The time the contact ended.</param>
    /// <param name="cancel">Whether the contact was cancelled.</param>
    private void Leave(HostTouchDevice touch, int timestamp, bool cancel)
    {
        var session = FindSession(touch);
        if (session is null)
        {
            return;
        }

        _ = session.Touches.Remove(touch);
        ((IManipulator)touch).ManipulationEnded(cancel);
        session.Process(timestamp);
        if (session.Touches.Count > 0 && !session.IsFinished)
        {
            return;
        }

        session.Finish(timestamp);
        _ = _sessions.Remove(session.Element);
    }
}
