// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the xps serialization manager async.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Naming", "RCS1047", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
public sealed class XpsSerializationManagerAsync : XpsSerializationManager
{
    /// <summary>Stores the subscribers of the xps serialization completed event.</summary>
    private XpsSerializationCompletedEventHandler _xpsSerializationCompleted;

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManagerAsync"/> class.</summary>
    /// <param name="packagingPolicy">The packaging policy.</param>
    /// <param name="batchMode">The batch mode.</param>
    public XpsSerializationManagerAsync(BasePackagingPolicy packagingPolicy, bool batchMode)
        : base(packagingPolicy, batchMode)
    {
    }

    /// <summary>Occurs when the xps serialization completed event is raised.</summary>
    public event XpsSerializationCompletedEventHandler XpsSerializationCompleted
    {
        add => _xpsSerializationCompleted += value;
        remove => _xpsSerializationCompleted -= value;
    }

    /// <summary>Performs the cancel async operation.</summary>
    public void CancelAsync() => throw new NotSupportedException("XpsSerializationManagerAsync.CancelAsync is not implemented by RPF yet.");
}
