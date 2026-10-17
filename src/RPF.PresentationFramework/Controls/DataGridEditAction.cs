// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify whether an edit is being canceled or committed.</summary>
public enum DataGridEditAction
{
    /// <summary>The edit is being canceled.</summary>
    Cancel = 0,

    /// <summary>The edit is being committed.</summary>
    Commit = 1,
}
