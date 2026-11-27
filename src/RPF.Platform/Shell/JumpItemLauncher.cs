// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Shell;

namespace RPF.Platform;

/// <summary>Runs the item of a jump list that the user chose on the launcher or the dock: it starts a task or opens a path, the same way on Linux and macOS.</summary>
internal static class JumpItemLauncher
{
    /// <summary>The program that opens a file with the application the user prefers for it on Linux.</summary>
    internal const string LinuxFileOpener = "xdg-open";

    /// <summary>The program that opens a file with the application the user prefers for it on macOS.</summary>
    internal const string MacFileOpener = "open";

    /// <summary>Gets the program that opens a file on this operating system.</summary>
    /// <returns>The macOS opener on macOS, else the freedesktop opener.</returns>
    internal static string FileOpener() => OperatingSystem.IsMacOS() ? MacFileOpener : LinuxFileOpener;

    /// <summary>Starts a task as a new process with its arguments and working directory, or opens a file or folder.</summary>
    /// <param name="item">The item.</param>
    internal static void Start(JumpItem item)
    {
        var info = item switch
        {
            JumpTask task => ForTask(task),
            JumpPath path => ForPath(path, FileOpener()),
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
    /// <param name="opener">The program that opens the path.</param>
    /// <returns>The start information.</returns>
    internal static ProcessStartInfo ForPath(JumpPath path, string opener)
    {
        var info = new ProcessStartInfo(opener) { UseShellExecute = false };
        info.ArgumentList.Add(path.Path);
        return info;
    }
}
