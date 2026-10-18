// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
// SerializerWriterEventHandlers.cs; retained source, license and hashes accompany this change.
using System.ComponentModel;

namespace System.Windows.Documents.Serialization;

#nullable disable annotations

/// <summary>Provides the completion status of an asynchronous writing operation.</summary>
public class WritingCompletedEventArgs : AsyncCompletedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="WritingCompletedEventArgs"/> class.</summary>
    /// <param name="cancelled">Whether the operation was cancelled.</param>
    /// <param name="state">The operation's user state.</param>
    /// <param name="exception">The operation's error.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public WritingCompletedEventArgs(bool cancelled, object state, Exception exception)
        : base(exception, cancelled, state)
    {
    }
}

#nullable restore annotations
