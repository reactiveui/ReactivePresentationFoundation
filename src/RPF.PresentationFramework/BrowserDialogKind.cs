// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Identifies a script-owned simple dialog.</summary>
public enum BrowserDialogKind
{
    /// <summary>Represents no dialog.</summary>
    None = 0,

    /// <summary>Acknowledges a message.</summary>
    Alert = 1,

    /// <summary>Requests an affirmative or negative answer.</summary>
    Confirm = 2,

    /// <summary>Requests text or cancellation.</summary>
    Prompt = 3,
}
