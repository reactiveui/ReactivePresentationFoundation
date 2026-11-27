// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Shell;

namespace RPF.Platform.Linux;

/// <summary>Runs the item of a jump list that the user chose on the launcher.</summary>
internal static class JumpItemLauncher
{
    /// <summary>The program that opens a file with the application the user prefers for it.</summary>
    private const string FileOpener = "xdg-open";

    /// <summary>Starts a task as a new process with its arguments and working directory, or opens a file or folder.</summary>
    /// <param name="item">The item.</param>
    internal static void Start(JumpItem item)
    {
        var info = item switch
        {
            JumpTask task => ForTask(task),
            JumpPath path => ForPath(path),
            _ => null,
        };
        if (info is null)
        {
            return;
        }

        try
        {
            using var process = Process.Start(info);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            // A program that cannot be started is not worth failing the application over; the user sees that nothing happened.
        }
    }

    /// <summary>Describes the process of a task.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The start information.</returns>
    internal static ProcessStartInfo ForTask(JumpTask task)
    {
        var program = string.IsNullOrEmpty(task.ApplicationPath) ? Environment.ProcessPath ?? string.Empty : task.ApplicationPath;
        var info = new ProcessStartInfo(program) { UseShellExecute = false };
        if (!string.IsNullOrEmpty(task.Arguments))
        {
            info.Arguments = task.Arguments;
        }

        if (!string.IsNullOrEmpty(task.WorkingDirectory))
        {
            info.WorkingDirectory = task.WorkingDirectory;
        }

        return info;
    }

    /// <summary>Describes the process that opens a file or folder.</summary>
    /// <param name="path">The path item.</param>
    /// <returns>The start information.</returns>
    private static ProcessStartInfo ForPath(JumpPath path)
    {
        var info = new ProcessStartInfo(FileOpener) { UseShellExecute = false };
        info.ArgumentList.Add(path.Path);
        return info;
    }
}
