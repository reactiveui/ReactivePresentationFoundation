// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.FolderHistoryOracle;

/// <summary>Observes the Windows Shell's implicit folder-dialog history.</summary>
internal static partial class Program
{
    /// <summary>Opens two WPF dialogs in a process with a unique application identity.</summary>
    /// <param name="args">Pass <c>no-default</c> and/or <c>add-to-recent</c> to change the second hint or recent option.</param>
    [STAThread]
    private static void Main(string[] args)
    {
        var noDefault = args.Contains("no-default", StringComparer.OrdinalIgnoreCase);
        var addToRecent = args.Contains("add-to-recent", StringComparer.OrdinalIgnoreCase);
        var identity = $"RPF.FolderHistoryOracle.{Guid.NewGuid():N}";
        Marshal.ThrowExceptionForHR(SetApplicationIdentity(identity));
        var root = Directory.CreateTempSubdirectory("rpf-wpf-folder-history-");
        var first = Directory.CreateDirectory(Path.Combine(root.FullName, "FIRST")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(root.FullName, "SECOND")).FullName;
        TextWriter output = Console.Out;
        output.WriteLine($"Application identity: {identity}\nFIRST: {first}\nSECOND: {second}");
        output.WriteLine("In the first dialog, navigate to SECOND and select it. Observe the second dialog's current folder before cancelling.");

        var initial = new OpenFolderDialog { Title = "RPF HISTORY ORACLE 1", InitialDirectory = first, AddToRecent = addToRecent };
        var result = initial.ShowDialog();
        output.WriteLine($"First result: {result}; folder: {initial.FolderName}");
        if (result != true)
        {
            return;
        }

        var next = new OpenFolderDialog { Title = "RPF HISTORY ORACLE 2", DefaultDirectory = noDefault ? null : first, AddToRecent = addToRecent };
        result = next.ShowDialog();
        output.WriteLine($"Second result: {result}; folder: {next.FolderName}");
    }

    /// <summary>Assigns the process a unique Shell application identity.</summary>
    /// <param name="identity">The application identity.</param>
    /// <returns>The HRESULT.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32.dll", EntryPoint = "SetCurrentProcessExplicitAppUserModelID", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SetApplicationIdentity(string identity);
}
