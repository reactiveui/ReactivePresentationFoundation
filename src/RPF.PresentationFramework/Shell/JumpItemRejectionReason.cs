// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

/// <summary>Describes why a <c>System.Windows.Shell.JumpItem</c> could not be added to the Jump List by the Windows shell.</summary>
public enum JumpItemRejectionReason
{
    /// <summary>The reason is not specified.</summary>
    None = 0,

    /// <summary>The <c>System.Windows.Shell.JumpItem</c> references an invalid file path, or the operating system does not support Jump Lists.</summary>
    InvalidItem = 1,

    /// <summary>The application is not registered to handle the file name extension of the <c>System.Windows.Shell.JumpItem</c>.</summary>
    NoRegisteredHandler = 2,

    /// <summary>The item was previously in the Jump List but was removed by the user.</summary>
    RemovedByUser = 3,
}
