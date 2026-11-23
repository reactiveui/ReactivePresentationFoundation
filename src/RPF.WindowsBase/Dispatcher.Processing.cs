// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Controls owner-thread scopes that suppress managed dispatcher processing.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Counts active processing suppression scopes on the owner thread.</summary>
    private int _processingDisabledCount;

    /// <summary>Temporarily prevents dispatcher frames and managed queue pumping.</summary>
    /// <returns>A value that restores processing when disposed on the owner thread.</returns>
    public DispatcherProcessingDisabled DisableProcessing()
    {
        VerifyAccess();
        ++_processingDisabledCount;
        return new(this);
    }

    /// <summary>Releases one processing suppression scope on the owning thread.</summary>
    internal void EnableProcessing()
    {
        VerifyAccess();
        --_processingDisabledCount;
    }

    /// <summary>Rejects entering a managed dispatcher processing loop while suppressed.</summary>
    internal void VerifyProcessingEnabled()
    {
        if (_processingDisabledCount == 0)
        {
            return;
        }

        throw new InvalidOperationException("Dispatcher processing has been disabled.");
    }
}
