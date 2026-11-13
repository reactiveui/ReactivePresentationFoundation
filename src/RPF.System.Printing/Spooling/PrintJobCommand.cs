// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>A command for one print job.</summary>
internal enum PrintJobCommand
{
    /// <summary>Holds the job back.</summary>
    Pause,

    /// <summary>Lets a paused job print.</summary>
    Resume,

    /// <summary>Removes the job from its queue.</summary>
    Cancel,

    /// <summary>Prints the job again from its start.</summary>
    Restart,
}
