// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

/// <summary>Ties a print system object to the thread that created it, as WPF does with a dispatcher object.</summary>
internal sealed class PrintSystemThreadAffinity
{
    /// <summary>The message of the failure when another thread uses the object.</summary>
    internal const string WrongThread = "The calling thread cannot access this object because a different thread owns it.";

    /// <summary>Stores the identifier of the thread that created the object.</summary>
    private readonly int _threadId = Environment.CurrentManagedThreadId;

    /// <summary>Fails when the calling thread is not the thread that created the object.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the object.</exception>
    internal void VerifyAccess()
    {
        if (_threadId == Environment.CurrentManagedThreadId)
        {
            return;
        }

        throw new InvalidOperationException(WrongThread);
    }
}
