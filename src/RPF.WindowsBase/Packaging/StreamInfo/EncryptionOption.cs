// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Specifies how the data of a compound file stream is encrypted.</summary>
public enum EncryptionOption
{
    /// <summary>The stream is not encrypted.</summary>
    None = 0,

    /// <summary>The stream is encrypted with rights management.</summary>
    RightsManagement = 1,
}
