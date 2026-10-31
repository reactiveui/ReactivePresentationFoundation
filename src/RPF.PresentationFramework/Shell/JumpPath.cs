// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Adds a file or folder path to a jump list.</summary>
public class JumpPath : JumpItem
{
    /// <summary>Gets or sets the path to the file or folder.</summary>
    public string Path { get; set; }
}

#nullable restore annotations
