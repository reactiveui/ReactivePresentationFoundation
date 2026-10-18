// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

/// <summary>Requests a UI Automation proxy for the specified window and item.</summary>
/// <param name="hwnd">The window handle.</param>
/// <param name="idChild">The child identifier.</param>
/// <param name="idObject">The object identifier.</param>
/// <returns>A proxy if supported; otherwise, null.</returns>
#nullable disable annotations
public delegate IRawElementProviderSimple ClientSideProviderFactoryCallback(IntPtr hwnd, int idChild, int idObject);
#nullable restore annotations
