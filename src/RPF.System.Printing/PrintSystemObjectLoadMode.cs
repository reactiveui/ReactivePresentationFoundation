// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintSystemObjectLoadMode values.</summary>
public enum PrintSystemObjectLoadMode
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies LoadUninitialized.</summary>
    LoadUninitialized = 1,

    /// <summary>Specifies LoadInitialized.</summary>
    LoadInitialized = 2,
}
