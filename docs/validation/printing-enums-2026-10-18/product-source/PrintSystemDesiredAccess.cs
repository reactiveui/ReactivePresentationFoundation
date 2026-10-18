// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintSystemDesiredAccess values.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1154", Justification = "Preserves the pinned WPF runtime enum field declaration order.")]
public enum PrintSystemDesiredAccess
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies AdministrateServer.</summary>
    AdministrateServer = 983_041,

    /// <summary>Specifies EnumerateServer.</summary>
    EnumerateServer = 131_074,

    /// <summary>Specifies UsePrinter.</summary>
    UsePrinter = 131_080,

    /// <summary>Specifies AdministratePrinter.</summary>
    AdministratePrinter = 983_052,
}
