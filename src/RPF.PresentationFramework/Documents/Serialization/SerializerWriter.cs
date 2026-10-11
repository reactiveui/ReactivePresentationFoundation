// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Documents.Serialization;

/// <summary>Defines the plug-in document serializer contract.</summary>
public abstract class SerializerWriter
{
    /// <summary>Initializes a new instance of the <see cref="SerializerWriter"/> class.</summary>
    protected SerializerWriter()
    {
    }

    /// <summary>Occurs when a print ticket is required.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    [SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    public abstract event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired;

    /// <summary>Occurs when writing progress changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    [SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    public abstract event WritingProgressChangedEventHandler WritingProgressChanged;

    /// <summary>Occurs when writing completes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    [SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    public abstract event WritingCompletedEventHandler WritingCompleted;

    /// <summary>Occurs when writing is cancelled.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    [SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "WPF requires this named delegate in the public event contract.")]
    public abstract event WritingCancelledEventHandler WritingCancelled;

    /// <summary>Writes the supplied visual.</summary>
    /// <param name="visual">The content to serialize.</param>
    public abstract void Write(Visual visual);

    /// <summary>Writes the supplied visual.</summary>
    /// <param name="visual">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    public abstract void Write(Visual visual, PrintTicket printTicket);

    /// <summary>Writes the supplied documentPaginator.</summary>
    /// <param name="documentPaginator">The content to serialize.</param>
    public abstract void Write(DocumentPaginator documentPaginator);

    /// <summary>Writes the supplied documentPaginator.</summary>
    /// <param name="documentPaginator">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    public abstract void Write(DocumentPaginator documentPaginator, PrintTicket printTicket);

    /// <summary>Writes the supplied fixedPage.</summary>
    /// <param name="fixedPage">The content to serialize.</param>
    public abstract void Write(FixedPage fixedPage);

    /// <summary>Writes the supplied fixedPage.</summary>
    /// <param name="fixedPage">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    public abstract void Write(FixedPage fixedPage, PrintTicket printTicket);

    /// <summary>Writes the supplied fixedDocument.</summary>
    /// <param name="fixedDocument">The content to serialize.</param>
    public abstract void Write(FixedDocument fixedDocument);

    /// <summary>Writes the supplied fixedDocument.</summary>
    /// <param name="fixedDocument">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    public abstract void Write(FixedDocument fixedDocument, PrintTicket printTicket);

    /// <summary>Writes the supplied fixedDocumentSequence.</summary>
    /// <param name="fixedDocumentSequence">The content to serialize.</param>
    public abstract void Write(FixedDocumentSequence fixedDocumentSequence);

    /// <summary>Writes the supplied fixedDocumentSequence.</summary>
    /// <param name="fixedDocumentSequence">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    public abstract void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket);

    /// <summary>Writes the supplied visual asynchronously.</summary>
    /// <param name="visual">The content to serialize.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual);

    /// <summary>Writes the supplied visual asynchronously.</summary>
    /// <param name="visual">The content to serialize.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual, object userState);

    /// <summary>Writes the supplied visual asynchronously.</summary>
    /// <param name="visual">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual, PrintTicket printTicket);

    /// <summary>Writes the supplied visual asynchronously.</summary>
    /// <param name="visual">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(Visual visual, PrintTicket printTicket, object userState);

    /// <summary>Writes the supplied documentPaginator asynchronously.</summary>
    /// <param name="documentPaginator">The content to serialize.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(DocumentPaginator documentPaginator);

    /// <summary>Writes the supplied documentPaginator asynchronously.</summary>
    /// <param name="documentPaginator">The content to serialize.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(DocumentPaginator documentPaginator, object userState);

    /// <summary>Writes the supplied documentPaginator asynchronously.</summary>
    /// <param name="documentPaginator">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket);

    /// <summary>Writes the supplied documentPaginator asynchronously.</summary>
    /// <param name="documentPaginator">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState);

    /// <summary>Writes the supplied fixedPage asynchronously.</summary>
    /// <param name="fixedPage">The content to serialize.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedPage fixedPage);

    /// <summary>Writes the supplied fixedPage asynchronously.</summary>
    /// <param name="fixedPage">The content to serialize.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedPage fixedPage, object userState);

    /// <summary>Writes the supplied fixedPage asynchronously.</summary>
    /// <param name="fixedPage">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedPage fixedPage, PrintTicket printTicket);

    /// <summary>Writes the supplied fixedPage asynchronously.</summary>
    /// <param name="fixedPage">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userState);

    /// <summary>Writes the supplied fixedDocument asynchronously.</summary>
    /// <param name="fixedDocument">The content to serialize.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocument fixedDocument);

    /// <summary>Writes the supplied fixedDocument asynchronously.</summary>
    /// <param name="fixedDocument">The content to serialize.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocument fixedDocument, object userState);

    /// <summary>Writes the supplied fixedDocument asynchronously.</summary>
    /// <param name="fixedDocument">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket);

    /// <summary>Writes the supplied fixedDocument asynchronously.</summary>
    /// <param name="fixedDocument">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState);

    /// <summary>Writes the supplied fixedDocumentSequence asynchronously.</summary>
    /// <param name="fixedDocumentSequence">The content to serialize.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence);

    /// <summary>Writes the supplied fixedDocumentSequence asynchronously.</summary>
    /// <param name="fixedDocumentSequence">The content to serialize.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState);

    /// <summary>Writes the supplied fixedDocumentSequence asynchronously.</summary>
    /// <param name="fixedDocumentSequence">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket);

    /// <summary>Writes the supplied fixedDocumentSequence asynchronously.</summary>
    /// <param name="fixedDocumentSequence">The content to serialize.</param>
    /// <param name="printTicket">The print settings for the content.</param>
    /// <param name="userState">State associated with the operation.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket, object userState);

    /// <summary>Cancels the asynchronous writing operation.</summary>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    [SuppressMessage("Naming", "SST1321:Remove async suffix from non-async methods", Justification = "WPF defines this method with an Async suffix and a void return type.")]
    public abstract void CancelAsync();

    /// <summary>Creates a writer for a batch of visuals.</summary>
    /// <returns>The batch writer.</returns>
    public abstract SerializerWriterCollator CreateVisualsCollator();

    /// <summary>Creates a batch writer with document sequence and document print settings.</summary>
    /// <param name="documentSequencePT">The document sequence print settings.</param>
    /// <param name="documentPT">The document print settings.</param>
    /// <returns>The batch writer.</returns>
    public abstract SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT, PrintTicket documentPT);
}
