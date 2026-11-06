// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.IO.Packaging;

/// <summary>Handles a package signature verification failure.</summary>
/// <param name="sender">The signature manager.</param>
/// <param name="e">The signature and verification result.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "WPF requires the InvalidSignatureEventHandler delegate name.")]
public delegate void InvalidSignatureEventHandler(object sender, SignatureVerificationEventArgs e);
