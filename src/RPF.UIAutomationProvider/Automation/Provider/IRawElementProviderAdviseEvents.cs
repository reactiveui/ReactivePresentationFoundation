// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Receives notifications when clients begin or stop listening for automation events.</summary>
[ComVisible(true)]
[Guid("a407b27b-0f6d-4427-9292-473c7bf93258")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRawElementProviderAdviseEvents : IRawElementProviderSimple
{
    /// <summary>Notifies the provider that a client is listening for an event.</summary>
    /// <param name="eventId">The identifier of the event being added.</param>
    /// <param name="properties">The identifiers of properties being added.</param>
    void AdviseEventAdded(
        int eventId,
        int[] properties);

    /// <summary>Notifies the provider that a client stopped listening for an event.</summary>
    /// <param name="eventId">The identifier of the event being removed.</param>
    /// <param name="properties">The identifiers of properties being removed.</param>
    void AdviseEventRemoved(
        int eventId,
        int[] properties);
}
