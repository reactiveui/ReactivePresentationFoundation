// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Identifies the composition event that clears keyboard focus.</summary>
public enum FocusLoss
{
    /// <summary>Keep focus during both composition events.</summary>
    None,

    /// <summary>Clear focus from the start handler.</summary>
    Start,

    /// <summary>Clear focus from the update handler.</summary>
    Update,

    /// <summary>Restore focus from the completion event raised during focus loss.</summary>
    Restore,
}
