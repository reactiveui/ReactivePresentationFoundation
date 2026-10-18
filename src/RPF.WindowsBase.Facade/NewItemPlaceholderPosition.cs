// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.ComponentModel;

/// <summary>Describes the position of the new item placeholder in an editable view.</summary>
public enum NewItemPlaceholderPosition
{
    /// <summary>Do not include a placeholder.</summary>
    None,

    /// <summary>Put the placeholder at the beginning.</summary>
    AtBeginning,

    /// <summary>Put the placeholder at the end.</summary>
    AtEnd,
}
