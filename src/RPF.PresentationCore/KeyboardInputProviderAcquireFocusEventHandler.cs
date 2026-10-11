// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Represents the method that handles an input provider's keyboard focus acquisition notification.</summary>
/// <param name="sender">The source of the notification.</param>
/// <param name="e">The notification data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF KeyboardInputProviderAcquireFocusEventHandler delegate name.")]
public delegate void KeyboardInputProviderAcquireFocusEventHandler(object sender, KeyboardInputProviderAcquireFocusEventArgs e);

#nullable restore annotations
