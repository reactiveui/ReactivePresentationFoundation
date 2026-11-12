// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Xps.Packaging;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print queue stream.</summary>
public class PrintQueueStream : Stream
{
    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <param name="printJobName">The print job name.</param>
    public PrintQueueStream(PrintQueue printQueue, string printJobName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <param name="printJobName">The print job name.</param>
    /// <param name="commitDataOnClose">The commit data on close.</param>
    public PrintQueueStream(PrintQueue printQueue, string printJobName, bool commitDataOnClose)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <param name="printJobName">The print job name.</param>
    /// <param name="commitDataOnClose">The commit data on close.</param>
    /// <param name="printTicket">The print ticket.</param>
    public PrintQueueStream(PrintQueue printQueue, string printJobName, bool commitDataOnClose, PrintTicket printTicket)
    {
    }

    /// <summary>Gets a value indicating whether can read applies.</summary>
    public override bool CanRead { get; }

    /// <summary>Gets a value indicating whether can seek applies.</summary>
    public override bool CanSeek { get; }

    /// <summary>Gets a value indicating whether can write applies.</summary>
    public override bool CanWrite { get; }

    /// <summary>Gets the job identifier.</summary>
    public int JobIdentifier { get; }

    /// <summary>Gets the length.</summary>
    public override long Length { get; }

    /// <summary>Gets or sets the position.</summary>
    public override long Position { get; set; }

    /// <summary>Performs the flush operation.</summary>
    public override void Flush() => throw new NotSupportedException("PrintQueueStream.Flush is not implemented by RPF yet.");

    /// <summary>Performs the handle packaging progress event operation.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The e.</param>
    public void HandlePackagingProgressEvent(object sender, PackagingProgressEventArgs e) =>
        throw new NotSupportedException("PrintQueueStream.HandlePackagingProgressEvent is not implemented by RPF yet.");

    /// <summary>Performs the read operation.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="count">The count.</param>
    /// <returns>The int32.</returns>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException("PrintQueueStream.Read is not implemented by RPF yet.");

    /// <summary>Performs the seek operation.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The origin.</param>
    /// <returns>The int64.</returns>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("PrintQueueStream.Seek is not implemented by RPF yet.");

    /// <summary>Sets the length.</summary>
    /// <param name="value">The value.</param>
    public override void SetLength(long value) => throw new NotSupportedException("PrintQueueStream.SetLength is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="count">The count.</param>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException("PrintQueueStream.Write is not implemented by RPF yet.");
}
