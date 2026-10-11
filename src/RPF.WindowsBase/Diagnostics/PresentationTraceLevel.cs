// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Diagnostics;

/// <summary>Describes how much detail to trace about a particular object.</summary>
public enum PresentationTraceLevel
{
    /// <summary>Trace no additional information.</summary>
    None = 0,

    /// <summary>Trace some additional information.</summary>
    Low = 1,

    /// <summary>Trace a medium amount of additional information.</summary>
    Medium = 2,

    /// <summary>Trace all available additional information.</summary>
    High = 3,
}
