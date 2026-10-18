// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Security.RightsManagement;

/// <summary>Indicates whether to request a temporary or permanent rights management user certificate.</summary>
public enum UserActivationMode
{
    /// <summary>Requests a permanent user certificate.</summary>
    Permanent = 0,

    /// <summary>Requests a temporary user certificate.</summary>
    Temporary = 1,
}
