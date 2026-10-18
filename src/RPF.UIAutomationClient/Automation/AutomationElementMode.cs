// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation;

/// <summary>Specifies the type of reference to use when returning automation elements.</summary>
public enum AutomationElementMode
{
    /// <summary>Specifies that returned automation elements contain cached information only.</summary>
    None,

    /// <summary>Specifies that returned automation elements contain a full reference to the underlying UI.</summary>
    Full,
}
