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
    /// <summary>Opens WPF dialogs with a specified or unique application identity.</summary>
    /// <param name="args">The options described in the probe README.</param>
    [STAThread]
    private static void Main(string[] args)
    {
        var noDefault = args.Contains("no-default", StringComparer.OrdinalIgnoreCase);
        var addToRecent = args.Contains("add-to-recent", StringComparer.OrdinalIgnoreCase);
        var seedOnly = args.Contains("seed-only", StringComparer.OrdinalIgnoreCase);
        var observeOnly = args.Contains("observe-only", StringComparer.OrdinalIgnoreCase);
        var suppliedIdentity = OptionValue(args, "identity=");
        var suppliedRoot = OptionValue(args, "root=");
        ValidateModes(seedOnly, observeOnly, suppliedIdentity, suppliedRoot);
        var identity = suppliedIdentity ?? $"RPF.FolderHistoryOracle.{Guid.NewGuid():N}";
        Marshal.ThrowExceptionForHR(SetApplicationIdentity(identity));
        var root = suppliedRoot is null ? Directory.CreateTempSubdirectory("rpf-wpf-folder-history-") : Directory.CreateDirectory(suppliedRoot);
        var first = Directory.CreateDirectory(Path.Combine(root.FullName, "FIRST")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(root.FullName, "SECOND")).FullName;
        TextWriter output = Console.Out;
        output.WriteLine($"Application identity: {identity}\nRoot: {root.FullName}\nFIRST: {first}\nSECOND: {second}");
        if (!observeOnly && !Seed(first, addToRecent, output))
        {
            return;
        }

        if (seedOnly)
        {
            return;
        }

        Observe(first, noDefault, addToRecent, output);
    }

    /// <summary>Checks that separate-process observation has the original identity and fixture.</summary>
    /// <param name="seedOnly">Whether only a seed dialog is requested.</param>
    /// <param name="observeOnly">Whether only an observation dialog is requested.</param>
    /// <param name="identity">The supplied application identity.</param>
    /// <param name="root">The supplied fixture root.</param>
    private static void ValidateModes(bool seedOnly, bool observeOnly, string? identity, string? root)
    {
        if (!observeOnly || (!seedOnly && identity is not null && root is not null))
        {
            return;
        }

        throw new ArgumentException("Observe-only requires identity and root from a seed run; modes cannot be combined.");
    }

    /// <summary>Presents a folder for the first acceptance.</summary>
    /// <param name="first">The initial folder.</param>
    /// <param name="addToRecent">Whether recent registration is enabled.</param>
    /// <param name="output">The console output.</param>
    /// <returns>Whether the first dialog was accepted.</returns>
    private static bool Seed(string first, bool addToRecent, TextWriter output)
    {
        output.WriteLine("In the first dialog, navigate to SECOND and select it.");
        var initial = new OpenFolderDialog { Title = "RPF HISTORY ORACLE 1", InitialDirectory = first, AddToRecent = addToRecent };
        var result = initial.ShowDialog();
        output.WriteLine($"First result: {result}; folder: {initial.FolderName}");
        return result == true;
    }

    /// <summary>Shows the later folder dialog for visual observation.</summary>
    /// <param name="first">The optional default folder.</param>
    /// <param name="noDefault">Whether to omit the default folder.</param>
    /// <param name="addToRecent">Whether recent registration is enabled.</param>
    /// <param name="output">The console output.</param>
    private static void Observe(string first, bool noDefault, bool addToRecent, TextWriter output)
    {
        output.WriteLine("Observe the current folder before cancelling the second dialog.");
        var next = new OpenFolderDialog { Title = "RPF HISTORY ORACLE 2", DefaultDirectory = noDefault ? null : first, AddToRecent = addToRecent };
        var result = next.ShowDialog();
        output.WriteLine($"Second result: {result}; folder: {next.FolderName}");
    }

    /// <summary>Finds a nonempty named option value.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="prefix">The option name and equals sign.</param>
    /// <returns>The supplied value, or null.</returns>
    private static string? OptionValue(string[] args, string prefix)
    {
        foreach (var argument in args)
        {
            if (argument.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && argument.Length > prefix.Length)
            {
                return argument[prefix.Length..];
            }
        }

        return null;
    }

    /// <summary>Assigns the process a unique Shell application identity.</summary>
    /// <param name="identity">The application identity.</param>
    /// <returns>The HRESULT.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32.dll", EntryPoint = "SetCurrentProcessExplicitAppUserModelID", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SetApplicationIdentity(string identity);
}
