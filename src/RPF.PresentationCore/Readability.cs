// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Controls whether localization tools may read a value.</summary>
public enum Readability
{
    /// <summary>Disallows reading.</summary>
    Unreadable = 0,
    /// <summary>Permits reading.</summary>
    Readable = 1,
    /// <summary>Inherits the surrounding metadata.</summary>
    Inherit = 2,
}
