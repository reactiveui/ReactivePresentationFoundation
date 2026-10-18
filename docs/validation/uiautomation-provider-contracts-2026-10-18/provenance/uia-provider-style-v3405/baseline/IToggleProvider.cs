// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>Exposes a control's ability to cycle toggle states.</summary>
    [ComVisible(true)]
    [Guid("56d00bd0-c4f4-433c-a836-1a52a57e0892")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IToggleProvider
    {
        /// <summary>Requests a change to this element's toggle state.</summary>
        void Toggle();

        /// <summary>Gets the current toggle state of this control.</summary>
        ToggleState ToggleState { get; }
    }
}
