// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Documents.Serialization;

/// <summary>Defines operations for writing a batch of visuals.</summary>
public abstract class SerializerWriterCollator
{
    /// <summary>Initializes a new instance of the <see cref="SerializerWriterCollator"/> class.</summary>
    protected SerializerWriterCollator()
    {
    }

    /// <summary>Begins a batch write operation.</summary>
    public abstract void BeginBatchWrite();

    /// <summary>Cancels the current synchronous write operation.</summary>
    public abstract void Cancel();

    /// <summary>Cancels the current asynchronous write operation.</summary>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void CancelAsync();

    /// <summary>Ends a batch write operation.</summary>
    public abstract void EndBatchWrite();

    /// <summary>Writes a visual to the batch.</summary>
    /// <param name="visual">The visual to write.</param>
    public abstract void Write(Visual visual);

    /// <summary>Writes a visual using the specified print ticket.</summary>
    /// <param name="visual">The visual to write.</param>
    /// <param name="printTicket">The print settings for the visual.</param>
    public abstract void Write(Visual visual, PrintTicket printTicket);

    /// <summary>Writes a visual to the batch asynchronously.</summary>
    /// <param name="visual">The visual to write.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual);

    /// <summary>Writes a visual asynchronously with caller-supplied state.</summary>
    /// <param name="visual">The visual to write.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual, object userState);

    /// <summary>Writes a visual asynchronously using the specified print ticket.</summary>
    /// <param name="visual">The visual to write.</param>
    /// <param name="printTicket">The print settings for the visual.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual, PrintTicket printTicket);

    /// <summary>Writes a visual asynchronously using the specified print ticket and caller-supplied state.</summary>
    /// <param name="visual">The visual to write.</param>
    /// <param name="printTicket">The print settings for the visual.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual, PrintTicket printTicket, object userState);
}
