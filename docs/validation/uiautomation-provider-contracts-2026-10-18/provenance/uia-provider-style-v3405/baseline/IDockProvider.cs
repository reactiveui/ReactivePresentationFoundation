// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>Exposes an element's ability to change docking.</summary>
    [ComVisible(true)]
    [Guid("159bc72c-4ad3-485e-9637-d7052edf0146")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDockProvider
    {
        /// <summary>Moves the window to the requested docking position.</summary>
        /// <param name="dockPosition">The docking position requested for the window.</param>
        void SetDockPosition(DockPosition dockPosition);

        /// <summary>Gets the element's current window docking position.</summary>
        DockPosition DockPosition { get; }
    }
}
