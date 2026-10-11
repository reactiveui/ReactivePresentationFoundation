// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Holds the preference that selects how the dispatcher reacts to request-processing failures.</summary>
public static partial class BaseCompatibilityPreferences
{
    /// <summary>Backs HandleDispatcherRequestProcessingFailure; the default is Continue.</summary>
    private static HandleDispatcherRequestProcessingFailureOptions _handleDispatcherRequestProcessingFailure;

    /// <summary>Describes how the dispatcher reacts to failures encountered while requesting processing.</summary>
    public enum HandleDispatcherRequestProcessingFailureOptions
    {
        /// <summary>Continues after the failure. The dispatcher may become unresponsive. This is the default.</summary>
        Continue = 0,

        /// <summary>Throws an exception so that the failure is reported immediately.</summary>
        Throw = 1,

        /// <summary>Resets the dispatcher state so that another request is tried the next time one is needed.</summary>
        Reset = 2,
    }

    /// <summary>
    /// Gets or sets how the dispatcher reacts when it cannot set a timer or post a message to itself.
    /// The value is not sealed and is read whenever the dispatcher needs it; the default is Continue.
    /// </summary>
    public static HandleDispatcherRequestProcessingFailureOptions HandleDispatcherRequestProcessingFailure
    {
        // No lock or seal is needed: the last writer wins when several threads change it.
        get => _handleDispatcherRequestProcessingFailure;
        set => _handleDispatcherRequestProcessingFailure = value;
    }
}
