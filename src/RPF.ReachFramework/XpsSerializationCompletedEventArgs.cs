// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source and license: validation/COHORTS.md (cohort BclPassiveEventPayloadsParityV3547); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Contains the result of an asynchronous XPS serialization operation.</summary>
public class XpsSerializationCompletedEventArgs : AsyncCompletedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="XpsSerializationCompletedEventArgs"/> class.</summary>
    /// <param name="canceled">Whether the operation was canceled.</param>
    /// <param name="state">The state associated with the operation.</param>
    /// <param name="exception">The operation error, if any.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit canonical WPF constructor and parameter names.")]
    public XpsSerializationCompletedEventArgs(bool canceled, object state, Exception exception)
        : base(exception, canceled, state)
    {
    }
}

#nullable restore annotations
