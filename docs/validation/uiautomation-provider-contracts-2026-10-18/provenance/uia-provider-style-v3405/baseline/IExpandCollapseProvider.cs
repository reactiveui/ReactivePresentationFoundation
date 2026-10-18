// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>Exposes a control's ability to expand and collapse.</summary>
    [ComVisible(true)]
    [Guid("d847d3a5-cab0-4a98-8c32-ecb45c59ad24")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IExpandCollapseProvider
    {
        /// <summary>Expands the element before returning to the caller.</summary>
        void Expand();

        /// <summary>Collapses the element before returning to the caller.</summary>
        void Collapse();

        /// <summary>Gets the element's current expansion or collapse state.</summary>
        ExpandCollapseState ExpandCollapseState { get; }
    }
}
