// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Windows.Xps.Packaging;

namespace System.Printing.Spooling;

/// <summary>A print job that is being spooled: the stream its document is written to and the calls that hand the data to the queue.</summary>
/// <remarks>An operation the print system refuses throws <see cref="Win32Exception"/> with a code of <see cref="PrintSpoolerError"/>.</remarks>
internal interface IPrintSpoolerJobWriter : IDisposable
{
    /// <summary>Gets the identifier of the job in its queue.</summary>
    int JobIdentifier { get; }

    /// <summary>Gets the stream the document is written to; it can be read and positioned.</summary>
    Stream SpoolStream { get; }

    /// <summary>Tells the queue that more bytes of the spool stream are ready to print.</summary>
    /// <param name="count">The number of bytes, counted from the bytes handed over before.</param>
    void Commit(int count);

    /// <summary>Tells the queue that parts of the document were written.</summary>
    /// <param name="action">The kind of part that was written.</param>
    /// <param name="count">The number of parts of that kind.</param>
    void ReportProgress(PackagingAction action, int count);

    /// <summary>Ends the job; the queue prints it.</summary>
    void End();

    /// <summary>Gives the job up; the queue drops it.</summary>
    void Abort();
}
