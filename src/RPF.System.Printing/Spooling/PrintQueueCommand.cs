// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>A command for a whole print queue.</summary>
internal enum PrintQueueCommand
{
    /// <summary>Stops the queue from printing its jobs.</summary>
    Pause,

    /// <summary>Lets a paused queue print again.</summary>
    Resume,

    /// <summary>Removes all jobs from the queue.</summary>
    Purge,
}
