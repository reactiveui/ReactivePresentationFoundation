// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>Exposes the value represented by a user interface element.</summary>
    [ComVisible(true)]
    [Guid("c7935180-6fb3-4201-b174-7df73adbf64a")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IValueProvider
    {
        /// <summary>Requests the value represented by this element.</summary>
        /// <param name="value">The string value requested for the element.</param>
        void SetValue([MarshalAs(UnmanagedType.LPWStr)] string value);

        /// <summary>Gets the string value represented by this control.</summary>
        string Value { get; }

        /// <summary>Gets whether the value can only be read.</summary>
        bool IsReadOnly
        {
            [return: MarshalAs(UnmanagedType.Bool)]
            get;
        }
    }
}
