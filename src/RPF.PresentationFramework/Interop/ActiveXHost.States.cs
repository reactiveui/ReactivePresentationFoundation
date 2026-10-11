// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/ActiveXHost.cs.
using System.Reflection;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>Moves the control of an <see cref="ActiveXHost"/> through the states of its OLE activation.</summary>
public partial class ActiveXHost
{
    /// <summary>The verb that activates a control in place (<c>OLEIVERB_INPLACEACTIVATE</c>).</summary>
    internal const int InPlaceActivateVerb = -5;

    /// <summary>The verb that gives the user interface to a control (<c>OLEIVERB_UIACTIVATE</c>).</summary>
    internal const int UIActivateVerb = -4;

    /// <summary>Moves the control up to a state, one step at a time: create it, run it, activate it in place and activate its user interface.</summary>
    /// <param name="state">The state to reach.</param>
    internal void TransitionUpTo(ActiveXHostState state)
    {
        if (_inTransition)
        {
            return;
        }

        _inTransition = true;
        try
        {
            while (state > _state)
            {
                var oldState = _state;
                StepUp();
                OnActiveXStateChange((int)oldState, (int)_state);
            }
        }
        finally
        {
            _inTransition = false;
        }
    }

    /// <summary>Moves the control down to a state, one step at a time: take its user interface, deactivate it in place, stop it and release it.</summary>
    /// <param name="state">The state to reach.</param>
    internal void TransitionDownTo(ActiveXHostState state)
    {
        if (_inTransition)
        {
            return;
        }

        _inTransition = true;
        try
        {
            while (state < _state)
            {
                var oldState = _state;
                StepDown();
                OnActiveXStateChange((int)oldState, (int)_state);
            }
        }
        finally
        {
            _inTransition = false;
        }
    }

    /// <summary>Asks the control to perform a verb.</summary>
    /// <param name="verb">The verb.</param>
    /// <returns><see langword="true"/> if the control accepted the verb.</returns>
    internal bool DoVerb(int verb) => _control is { } control && control.DoVerb(verb, _parentHandle, _bounds) == 0;

    /// <summary>Takes one step up from the current state.</summary>
    private void StepUp()
    {
        if (_state == ActiveXHostState.None)
        {
            LoadControl();
            return;
        }

        if (_state == ActiveXHostState.Loaded)
        {
            RunControl();
            return;
        }

        if (_state == ActiveXHostState.Running)
        {
            ActivateInPlace();
            return;
        }

        if (_state == ActiveXHostState.InPlaceActive)
        {
            _ = DoVerb(UIActivateVerb);
            _state = ActiveXHostState.UIActive;
            return;
        }

        _state = (ActiveXHostState)((int)_state + 1);
    }

    /// <summary>Takes one step down from the current state.</summary>
    private void StepDown()
    {
        if (_state == ActiveXHostState.UIActive)
        {
            _ = _control?.UIDeactivate();
            _state = ActiveXHostState.InPlaceActive;
            return;
        }

        if (_state == ActiveXHostState.InPlaceActive)
        {
            _control?.InPlaceDeactivate();
            _state = ActiveXHostState.Running;
            return;
        }

        if (_state == ActiveXHostState.Running)
        {
            StopControl();
            return;
        }

        if (_state == ActiveXHostState.Loaded)
        {
            ReleaseControl();
            return;
        }

        _state = ActiveXHostState.UIActive;
    }

    /// <summary>Creates the control, which makes the host loaded.</summary>
    private void LoadControl()
    {
        var control = CreateActiveXObject(_clsid);
        _control = control;
        _state = ActiveXHostState.Loaded;
        AttachInterfaces(control);
    }

    /// <summary>Gives the control its site if it asks for it first, and listens to its events, which makes the host running.</summary>
    private void RunControl()
    {
        if (_control is { } control)
        {
            if (control.NeedsClientSiteFirst)
            {
                control.SetClientSite(true);
            }

            control.Run();
            StartEvents();
        }

        _state = ActiveXHostState.Running;
    }

    /// <summary>Activates the control in place, which gives it a window.</summary>
    private void ActivateInPlace()
    {
        try
        {
            _ = DoVerb(InPlaceActivateVerb);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            throw new TargetInvocationException($"Failed to create the window for ActiveX control {GetType().Name}.", error);
        }

        _state = ActiveXHostState.InPlaceActive;
    }

    /// <summary>Stops listening to the events of the control and takes its site away, which leaves the host loaded.</summary>
    private void StopControl()
    {
        StopEvents();
        _control?.SetClientSite(false);
        _state = ActiveXHostState.Loaded;
    }

    /// <summary>Releases the control, which makes the host passive.</summary>
    private void ReleaseControl()
    {
        if (_control is { } control)
        {
            DetachInterfaces();
            _control = null;
            control.Dispose();
        }

        _controlHandle = 0;
        _state = ActiveXHostState.None;
    }

    /// <summary>Lets the derived class and the site start to listen to the events of the control.</summary>
    private void StartEvents()
    {
        if (!_sinkAttached)
        {
            _sinkAttached = true;
            CreateSink();
        }

        _control?.StartEvents();
    }

    /// <summary>Lets the derived class and the site stop listening to the events of the control.</summary>
    private void StopEvents()
    {
        if (_sinkAttached)
        {
            _sinkAttached = false;
            DetachSink();
        }

        _control?.StopEvents();
    }
}
