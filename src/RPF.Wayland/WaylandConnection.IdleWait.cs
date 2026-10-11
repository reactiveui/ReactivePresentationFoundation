// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Interop;

namespace RPF.Wayland;

/// <summary>Combines the Wayland socket with the application wake pipe.</summary>
internal sealed unsafe partial class WaylandConnection
{
    /// <summary>The compositor socket and the wake-pipe reader.</summary>
    private const int WaitDescriptorCount = 2;

    /// <summary>Serializes wake writes, drain and descriptor retirement.</summary>
    private readonly Lock _idleGate = new();

    /// <summary>The application-side read end of the optional wake pipe.</summary>
    private int _wakeRead = -1;

    /// <summary>The posting threads' write end of the optional wake pipe.</summary>
    private int _wakeWrite = -1;

    /// <summary>Indicates that the pipe already holds a wake byte.</summary>
    private bool _wakePending;

    /// <summary>Creates the wake pipe on the owner thread when the application opts into waiting.</summary>
    /// <returns>Whether interrupts can be combined with the compositor wait.</returns>
    internal bool EnableIdleWait()
    {
        if (_wakeRead >= 0)
        {
            return true;
        }

        var descriptors = stackalloc int[2];
        if (LibC.CreatePipe(descriptors, LibC.CloseOnExec | LibC.NonBlocking) != 0)
        {
            return false;
        }

        lock (_idleGate)
        {
            _wakeRead = descriptors[0];
            _wakeWrite = descriptors[1];
        }

        return true;
    }

    /// <summary>Interrupts a pending or future owner-thread wait.</summary>
    internal void SignalIdleWait()
    {
        lock (_idleGate)
        {
            if (_wakePending || _wakeWrite < 0)
            {
                return;
            }

            byte wake = 1;
            nint count;
            do
            {
                count = LibC.Write(_wakeWrite, &wake, 1);
            }
            while (count < 0 && LastError() == LibC.Interrupted);

            _wakePending = count == 1;
        }
    }

    /// <summary>Waits for the compositor or a dispatcher post without consuming Wayland messages.</summary>
    /// <param name="timeoutMilliseconds">The wait limit, or minus one for no limit.</param>
    internal void WaitForWork(int timeoutMilliseconds)
    {
        var descriptors = stackalloc PollDescriptor[WaitDescriptorCount];
        descriptors[0] = new() { Descriptor = _socketDescriptor, Events = LibC.PollIn };
        descriptors[1] = new() { Descriptor = _wakeRead, Events = LibC.PollIn };
        if (LibC.Poll(descriptors, WaitDescriptorCount, timeoutMilliseconds) <= 0 || (descriptors[1].ReturnedEvents & LibC.PollIn) == 0)
        {
            return;
        }

        lock (_idleGate)
        {
            byte wake;
            nint count;
            do
            {
                count = LibC.Read(_wakeRead, &wake, 1);
            }
            while (count < 0 && LastError() == LibC.Interrupted);

            _wakePending = false;
        }
    }

    /// <summary>Closes the wake pipe after preventing further writes.</summary>
    private void CloseIdleWait()
    {
        lock (_idleGate)
        {
            if (_wakeRead < 0)
            {
                return;
            }

            _ = LibC.Close(_wakeRead);
            _ = LibC.Close(_wakeWrite);
            _wakeRead = -1;
            _wakeWrite = -1;
            _wakePending = false;
        }
    }
}
