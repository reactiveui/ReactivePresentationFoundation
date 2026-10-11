// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Represents the state of content loading asynchronously into an element.</summary>
[ComVisible(true)]
[Guid("d8e55844-7043-4edc-979d-593cc6b4775e")]
public enum AsyncContentLoadedState
{
    /// <summary>Content is beginning to load asynchronously.</summary>
    Beginning,

    /// <summary>Content is continuing to load asynchronously.</summary>
    Progress,

    /// <summary>Content has finished loading or has been stopped.</summary>
    Completed,
}
