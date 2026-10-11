// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes an element's ability to listen for synchronized input.</summary>
[ComVisible(true)]
[Guid("29db1a06-02ce-4cf7-9b42-565d4fab20ee")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISynchronizedInputProvider
{
    /// <summary>Begins listening for the next input event of the specified type.</summary>
    /// <param name="inputType">The type of input to synchronize.</param>
    /// <remarks>Listening ends after input is received and the corresponding automation event is raised.</remarks>
    void StartListening(SynchronizedInputType inputType);

    /// <summary>Stops listening for synchronized input and restores normal input handling.</summary>
    void Cancel();
}
