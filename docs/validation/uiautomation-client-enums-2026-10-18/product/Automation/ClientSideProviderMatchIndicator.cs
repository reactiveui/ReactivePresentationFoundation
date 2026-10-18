// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation;

/// <summary>Specifies how client-side provider window classes are matched.</summary>
[System.Flags]
public enum ClientSideProviderMatchIndicator
{
    /// <summary>Uses full class name comparison and allows matching the underlying base class name.</summary>
    None = 0x00,

    /// <summary>Uses substring comparison when comparing class names.</summary>
    AllowSubstringMatch = 0x01,

    /// <summary>Disables checking the real class name or base class.</summary>
    DisallowBaseClassNameMatch = 0x02,
}
