// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Specifies an input method composition transition.</summary>
public enum ServoCompositionState
{
    /// <summary>Starts a composition.</summary>
    Start = 0,

    /// <summary>Updates the composition text.</summary>
    Update = 1,

    /// <summary>Ends the composition with its committed text.</summary>
    End = 2,

    /// <summary>Dismisses the input method without text.</summary>
    Dismiss = 3,
}
