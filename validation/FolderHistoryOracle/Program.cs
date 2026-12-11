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
        var explicitClient = args.Contains("explicit-client", StringComparer.OrdinalIgnoreCase);
        var throwOnAccept = args.Contains("throw-on-accept", StringComparer.OrdinalIgnoreCase);
        ValidateExplicitClient(explicitClient, throwOnAccept, seedOnly, observeOnly);
        var clientGuid = explicitClient ? Guid.NewGuid() : (Guid?)null;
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
        output.WriteLine($"ClientGuid: {clientGuid}");
        if (!observeOnly && !Seed(first, second, addToRecent, clientGuid, throwOnAccept, output))
        {
            return;
        }

        if (seedOnly)
        {
            return;
        }

        Observe(first, noDefault, addToRecent, clientGuid, output);
    }

    /// <summary>Checks that explicit-client comparisons use one shared, fresh identifier.</summary>
    /// <param name="explicitClient">Whether to assign a fresh client identifier.</param>
    /// <param name="throwOnAccept">Whether the acceptance callback throws.</param>
    /// <param name="seedOnly">Whether only the first dialog is shown.</param>
    /// <param name="observeOnly">Whether only the second dialog is shown.</param>
    private static void ValidateExplicitClient(bool explicitClient, bool throwOnAccept, bool seedOnly, bool observeOnly)
    {
        if (throwOnAccept && !explicitClient)
        {
            throw new ArgumentException("throw-on-accept requires explicit-client.");
        }

        if (!explicitClient || (!seedOnly && !observeOnly))
        {
            return;
        }

        throw new ArgumentException("explicit-client requires both dialogs in one process.");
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
    /// <param name="second">The expected selected folder.</param>
    /// <param name="addToRecent">Whether recent registration is enabled.</param>
    /// <param name="clientGuid">The optional shared client identifier.</param>
    /// <param name="throwOnAccept">Whether the FolderOk handler throws.</param>
    /// <param name="output">The console output.</param>
    /// <returns>Whether the first dialog was accepted.</returns>
    private static bool Seed(string first, string second, bool addToRecent, Guid? clientGuid, bool throwOnAccept, TextWriter output)
    {
        output.WriteLine("In the first dialog, open SECOND as the current folder, then select it.");
        var initial = new OpenFolderDialog { Title = "RPF HISTORY ORACLE 1", InitialDirectory = first, AddToRecent = addToRecent, ClientGuid = clientGuid };
        var callbackFolder = (string?)null;
        var failure = new InvalidOperationException("Intentional FolderOk probe failure.");
        if (throwOnAccept)
        {
            initial.FolderOk += (_, _) =>
            {
                callbackFolder = initial.FolderName;
                output.WriteLine($"FolderOk callback folder: {callbackFolder}");
                throw failure;
            };
        }

        try
        {
            var result = initial.ShowDialog();
            output.WriteLine($"First result: {result}; folder: {initial.FolderName}");
            return throwOnAccept ? IsExpectedFolder(callbackFolder, second) : result == true && IsExpectedFolder(initial.FolderName, second);
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception, failure))
        {
            output.WriteLine($"First result: callback exception propagated; folder: {initial.FolderName}");
            return IsExpectedFolder(callbackFolder, second);
        }
    }

    /// <summary>Checks that a probe reached the intended selection.</summary>
    /// <param name="folder">The folder seen by the probe.</param>
    /// <param name="expected">The expected selection.</param>
    /// <returns>Whether the intended folder was observed.</returns>
    private static bool IsExpectedFolder(string? folder, string expected) =>
        string.Equals(folder, expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>Shows the later folder dialog for visual observation.</summary>
    /// <param name="first">The optional default folder.</param>
    /// <param name="noDefault">Whether to omit the default folder.</param>
    /// <param name="addToRecent">Whether recent registration is enabled.</param>
    /// <param name="clientGuid">The optional shared client identifier.</param>
    /// <param name="output">The console output.</param>
    private static void Observe(string first, bool noDefault, bool addToRecent, Guid? clientGuid, TextWriter output)
    {
        output.WriteLine("Observe the current folder before cancelling the second dialog.");
        var next = new OpenFolderDialog { Title = "RPF HISTORY ORACLE 2", DefaultDirectory = noDefault ? null : first, AddToRecent = addToRecent, ClientGuid = clientGuid };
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
