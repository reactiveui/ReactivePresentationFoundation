// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, SerializerWriterEventHandlers.cs.
namespace System.Windows.Documents.Serialization;

#nullable disable annotations

/// <summary>Provides the error associated with a cancelled writing operation.</summary>
public class WritingCancelledEventArgs : EventArgs
{
    /// <summary>The original operation error, including null.</summary>
    private readonly Exception _exception;

    /// <summary>Initializes a new instance of the <see cref="WritingCancelledEventArgs"/> class.</summary>
    /// <param name="exception">The operation's error.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical metadata without synthesized attributes.")]
    public WritingCancelledEventArgs(Exception exception)
    {
        _exception = exception;
    }

    /// <summary>Gets the operation's error.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without synthesized attributes.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserves the canonical backing field and explicit getter metadata.")]
    public Exception Error
    {
        get => _exception;
    }
}

#nullable restore annotations
