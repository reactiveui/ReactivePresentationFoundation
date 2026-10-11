// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Xps.Packaging;

/// <summary>Specifies the XpsDigSigPartAlteringRestrictions enumeration contract.</summary>
[System.Flags]
public enum XpsDigSigPartAlteringRestrictions
{
    /// <summary>The None value.</summary>
    None = 0,

    /// <summary>The CoreMetadata value.</summary>
    CoreMetadata = 1,

    /// <summary>The Annotations value.</summary>
    Annotations = 2,

    /// <summary>The SignatureOrigin value.</summary>
    SignatureOrigin = 4,
}
