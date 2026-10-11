// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Describes a task that the jump list offers, which launches an application with arguments.</summary>
public class JumpTask : JumpItem
{
    /// <summary>Gets or sets the path of the application that the task launches.</summary>
    public string ApplicationPath { get; set; }

    /// <summary>Gets or sets the command-line arguments that the task passes to the application.</summary>
    public string Arguments { get; set; }

    /// <summary>Gets or sets the tooltip text of the task.</summary>
    public string Description { get; set; }

    /// <summary>Gets or sets the index of the icon in the icon resource.</summary>
    public int IconResourceIndex { get; set; }

    /// <summary>Gets or sets the path of the file that holds the task icon.</summary>
    public string IconResourcePath { get; set; }

    /// <summary>Gets or sets the title shown for the task.</summary>
    public string Title { get; set; }

    /// <summary>Gets or sets the working directory the application starts in.</summary>
    public string WorkingDirectory { get; set; }
}

#nullable restore annotations
