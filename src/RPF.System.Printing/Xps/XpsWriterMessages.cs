// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps;

/// <summary>Holds the messages of the XPS document writer failures. The wording follows the WPF resources where WPF has one.</summary>
internal static class XpsWriterMessages
{
    /// <summary>A batch writer that writes in the background was asked to write at once.</summary>
    internal const string BatchAsync = "Batch Writer is using asynchronous writes and cannot process synchronous writes.";

    /// <summary>A batch writer was used after its batch ended or was canceled.</summary>
    internal const string BatchDoneWriting = "Batch Writer is done writing and cannot process any more batch write requests.";

    /// <summary>The document writer was used directly while a batch writer is open.</summary>
    internal const string BatchMode = "Document Writer is in batch mode and cannot process non-batch write requests.";

    /// <summary>A batch writer that writes at once was asked to write or cancel in the background.</summary>
    internal const string BatchSync = "Batch Writer is using synchronous writes and cannot process asynchronous writes.";

    /// <summary>A canceled write was canceled again.</summary>
    internal const string Cancelled = "Write has already been canceled.";

    /// <summary>The document writer was used after it finished writing.</summary>
    internal const string DoneWriting = "Document Writer is done writing and cannot process any more write requests.";

    /// <summary>A package to copy has no fixed document sequence. WPF has no text for this failure.</summary>
    internal const string InvalidXps = "The XPS document has no fixed document sequence.";

    /// <summary>A writer was used from a thread other than the one that first used it.</summary>
    internal const string WrongThread = "The calling thread cannot access this object because a different thread owns it.";

    /// <summary>A cancellation was asked for before anything was written.</summary>
    internal const string WriteNotCalled = "Must call Write before calling cancel.";

    /// <summary>A batch was ended before anything was written. WPF has no text for this failure.</summary>
    internal const string WriteNotCalledEndBatchWrite = "Must call Write before ending the batch.";
}
