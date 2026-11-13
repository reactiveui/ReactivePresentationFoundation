// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/SerializerFactory/XpsSerializerWriterCollator.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO.Packaging;
using System.Printing;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Writes a batch of visuals as an XPS package into a stream. Ending the batch closes the package.</summary>
/// <param name="collator">The collator of the document writer.</param>
/// <param name="document">The document of the package.</param>
/// <param name="package">The package.</param>
[SuppressMessage("Naming", "RCS1047", Justification = "SerializerWriterCollator declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "SerializerWriterCollator declares these event-based asynchronous members with the Async suffix.")]
internal sealed class XpsSerializerWriterCollator(SerializerWriterCollator collator, XpsDocument document, Package package) : SerializerWriterCollator
{
    /// <summary>Stores whether the batch has ended and the package is closed.</summary>
    private bool _isClosed;

    /// <summary>Gets the collator of the document writer.</summary>
    /// <exception cref="XpsSerializationException">The batch has ended.</exception>
    private SerializerWriterCollator Collator => _isClosed ? throw new XpsSerializationException(XpsSerializationMessages.WriterIsClosed) : collator;

    /// <inheritdoc/>
    public override void BeginBatchWrite() => Collator.BeginBatchWrite();

    /// <inheritdoc/>
    public override void Cancel() => Collator.Cancel();

    /// <inheritdoc/>
    public override void CancelAsync() => Collator.CancelAsync();

    /// <inheritdoc/>
    public override void EndBatchWrite()
    {
        var current = Collator;
        _isClosed = true;
        try
        {
            current.EndBatchWrite();
        }
        finally
        {
            document.Close();
            package.Close();
        }
    }

    /// <inheritdoc/>
    public override void Write(Visual visual) => Collator.Write(visual);

    /// <inheritdoc/>
    public override void Write(Visual visual, PrintTicket printTicket) => Collator.Write(visual, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual) => Collator.WriteAsync(visual);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual, object userState) => Collator.WriteAsync(visual, userState);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual, PrintTicket printTicket) => Collator.WriteAsync(visual, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState) => Collator.WriteAsync(visual, printTicket, userState);
}
