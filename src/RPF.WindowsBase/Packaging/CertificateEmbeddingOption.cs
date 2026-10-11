// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Options for storing the signing Certificate.</summary>
public enum CertificateEmbeddingOption
{
    /// <summary>Embed certificate in its own PackagePart (or share if same cert already exists).</summary>
    InCertificatePart = 0,

    /// <summary>Embed certificate within the signature PackagePart.</summary>
    InSignaturePart = 1,

    /// <summary>Do not embed.</summary>
    NotEmbedded = 2,
}
