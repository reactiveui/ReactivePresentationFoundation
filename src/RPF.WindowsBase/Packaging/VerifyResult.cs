// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Describes the result of verifying a package digital signature.</summary>
public enum VerifyResult
{
    /// <summary>Verification succeeded.</summary>
    Success = 0,

    /// <summary>The signature was invalid because tampering was detected.</summary>
    InvalidSignature = 1,

    /// <summary>A certificate was not embedded and the caller did not supply one.</summary>
    CertificateRequired = 2,

    /// <summary>The certificate was invalid.</summary>
    InvalidCertificate = 3,

    /// <summary>A package part referenced by the signature was missing.</summary>
    ReferenceNotFound = 4,

    /// <summary>The package was not signed.</summary>
    NotSigned = 5,
}
