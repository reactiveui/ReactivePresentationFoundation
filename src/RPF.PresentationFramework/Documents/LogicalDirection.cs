// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Specifies the insertion side of a text position.</summary>
public enum LogicalDirection
{
    /// <summary>Associates the position with preceding content.</summary>
    Backward,

    /// <summary>Associates the position with following content.</summary>
    Forward,
}
