// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.WindowsBase.Tests;

/// <summary>An ActiveX host for the tests: the real host with its constructor and protected members opened up.</summary>
internal sealed class TestActiveXHost : ActiveXHost
{
    /// <summary>Initializes a new instance of the <see cref="TestActiveXHost"/> class.</summary>
    /// <param name="clsid">The class of the hosted control.</param>
    internal TestActiveXHost(Guid clsid)
        : base(clsid)
    {
    }

    /// <summary>Gets the state changes the host reported, as old and new state.</summary>
    internal List<(int Old, int New)> Changes { get; } = [];

    /// <summary>Gets or sets an action that runs after every state change, to let a test call back into the host.</summary>
    internal Action? Observer { get; set; }

    /// <summary>Gets the number of times the control was attached.</summary>
    internal int Attached { get; private set; }

    /// <summary>Gets the number of times the control was detached.</summary>
    internal int Detached { get; private set; }

    /// <summary>Gets whether the host was disposed.</summary>
    internal bool Disposed => IsDisposed;

    /// <summary>Builds the window of the control.</summary>
    /// <param name="parent">The parent window.</param>
    /// <returns>The window of the control.</returns>
    internal IntPtr Build(nint parent) => BuildWindowCore(new(null, parent)).Handle;

    /// <summary>Reports a new bounding box, as layout does.</summary>
    /// <param name="boundingBox">The bounding box in device pixels.</param>
    internal void Position(Rect boundingBox) => OnWindowPositionChanged(boundingBox);

    /// <inheritdoc/>
    internal override void AttachInterfaces(IActiveXControl nativeActiveXObject) => Attached++;

    /// <inheritdoc/>
    internal override void DetachInterfaces() => Detached++;

    /// <inheritdoc/>
    internal override void OnActiveXStateChange(int oldState, int newState)
    {
        Changes.Add((oldState, newState));
        Observer?.Invoke();
    }
}
