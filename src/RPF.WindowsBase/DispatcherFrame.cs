// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Controls the lifetime of an owner-thread dispatcher loop.</summary>
public class DispatcherFrame : DispatcherObject
{
    /// <summary>Determines whether dispatcher exit requests end this frame.</summary>
    private readonly bool _exitWhenRequested;

    /// <summary>Determines whether shutdown ends a noncooperative native-dialog frame.</summary>
    private readonly bool _exitOnShutdown;

    /// <summary>Stores the explicitly requested continuation state.</summary>
    private bool _continue = true;

    /// <summary>Initializes a new instance of the <see cref="DispatcherFrame"/> class.</summary>
    public DispatcherFrame()
        : this(true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherFrame"/> class.</summary>
    /// <param name="exitWhenRequested">Whether dispatcher exit requests end this frame.</param>
    public DispatcherFrame(bool exitWhenRequested)
        : this(exitWhenRequested, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherFrame"/> class for a native dialog.</summary>
    /// <param name="exitWhenRequested">Whether dispatcher exit requests end this frame.</param>
    /// <param name="exitOnShutdown">Whether dispatcher shutdown ends this frame.</param>
    internal DispatcherFrame(bool exitWhenRequested, bool exitOnShutdown)
    {
        _exitWhenRequested = exitWhenRequested;
        _exitOnShutdown = exitOnShutdown;
    }

    /// <summary>Gets or sets whether this frame continues processing work.</summary>
    public bool Continue
    {
        get => Volatile.Read(ref _continue) && (!_exitWhenRequested || !Dispatcher.ShouldExitFrame)
            && (!_exitOnShutdown || !Dispatcher.HasShutdownStarted);
        set
        {
            Volatile.Write(ref _continue, value);
            Dispatcher.WakeFrame();
        }
    }

    /// <summary>Gets the raw continuation flag without taking the dispatcher queue lock.</summary>
    internal bool IsContinuationRequested => Volatile.Read(ref _continue);
}
