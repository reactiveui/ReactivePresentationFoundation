// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Describes the set of states a toggleable control can be in.</summary>
[ComVisible(true)]
[Guid("ad7db4af-7166-4478-a402-ad5b77eab2fa")]
public enum ToggleState
{
    /// <summary>The element is not activated.</summary>
    Off = 0,

    /// <summary>The element is activated.</summary>
    On = 1,

    /// <summary>The element is in an indeterminate state.</summary>
    Indeterminate = 2,
}
