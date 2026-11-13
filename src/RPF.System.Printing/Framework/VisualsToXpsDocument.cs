// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Windows.Documents.Serialization;
using System.Windows.Media;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Represents the visuals to xps document.</summary>
[SuppressMessage("Naming", "RCS1047", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "CA1725", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriterCollator.")]
[SuppressMessage("Naming", "SST1318", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriterCollator.")]
public class VisualsToXpsDocument : SerializerWriterCollator
{
    /// <summary>Initializes a new instance of the <see cref="VisualsToXpsDocument"/> class.</summary>
    internal VisualsToXpsDocument()
    {
    }

    /// <summary>Performs the begin batch write operation.</summary>
    public override void BeginBatchWrite() => throw new NotSupportedException("VisualsToXpsDocument.BeginBatchWrite is not implemented by RPF yet.");

    /// <summary>Performs the cancel operation.</summary>
    public override void Cancel() => throw new NotSupportedException("VisualsToXpsDocument.Cancel is not implemented by RPF yet.");

    /// <summary>Performs the cancel async operation.</summary>
    public override void CancelAsync() => throw new NotSupportedException("VisualsToXpsDocument.CancelAsync is not implemented by RPF yet.");

    /// <summary>Performs the end batch write operation.</summary>
    public override void EndBatchWrite() => throw new NotSupportedException("VisualsToXpsDocument.EndBatchWrite is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="visual">The visual.</param>
    public override void Write(Visual visual) => throw new NotSupportedException("VisualsToXpsDocument.Write(Visual) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void Write(Visual visual, PrintTicket printTicket) =>
        throw new NotSupportedException("VisualsToXpsDocument.Write(Visual, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    public override void WriteAsync(Visual visual) => throw new NotSupportedException("VisualsToXpsDocument.WriteAsync(Visual) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(Visual visual, object userSuppliedState) =>
        throw new NotSupportedException("VisualsToXpsDocument.WriteAsync(Visual, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void WriteAsync(Visual visual, PrintTicket printTicket) =>
        throw new NotSupportedException("VisualsToXpsDocument.WriteAsync(Visual, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(Visual visual, PrintTicket printTicket, object userSuppliedState) =>
        throw new NotSupportedException("VisualsToXpsDocument.WriteAsync(Visual, PrintTicket, Object) is not implemented by RPF yet.");
}
