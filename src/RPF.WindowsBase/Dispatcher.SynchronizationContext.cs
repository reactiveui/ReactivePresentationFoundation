// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Runs synchronous context callbacks through the owner exception route.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Invokes a context callback and offers failures to dispatcher handlers.</summary>
    /// <param name="callback">The callback to invoke on this dispatcher.</param>
    /// <param name="state">The callback state.</param>
    internal void InvokeSynchronizationCallback(SendOrPostCallback callback, object? state)
    {
        VerifyAccess();
        try
        {
            callback(state);
        }
        catch (Exception exception)
        {
            HandleUnhandledException(exception);
        }
    }
}
