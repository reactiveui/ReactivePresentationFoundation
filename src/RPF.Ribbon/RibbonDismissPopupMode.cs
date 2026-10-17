// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
namespace System.Windows.Controls.Ribbon;

/// <summary>Specifies when a Ribbon popup is dismissed.</summary>
public enum RibbonDismissPopupMode
{
    /// <summary>Always dismisses the popup.</summary>
    Always = 0,

    /// <summary>Dismisses the popup when the mouse is physically outside it.</summary>
    MousePhysicallyNotOver = 1,
}
