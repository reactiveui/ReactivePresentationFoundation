// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderRootAppearanceOracle;

/// <summary>Displays the native WPF folder dialog for manual navigation-root observation.</summary>
internal static class Program
{
    /// <summary>The delay before creating a missing root.</summary>
    private const int DelaySeconds = 20;

    /// <summary>Runs an initially absent root or the existing-root control.</summary>
    /// <param name="args">Pass <c>existing</c> for the control.</param>
    [STAThread]
    private static void Main(string[] args)
    {
        var existing = args.Length > 0 && string.Equals(args[0], "existing", StringComparison.Ordinal);
        var parent = Directory.CreateTempSubdirectory("rpf-wpf-root-oracle-");
        var root = Path.Combine(parent.FullName, "RPF-ORACLE-ROOT");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(DelaySeconds) };
        void CreateRoot() => _ = Directory.CreateDirectory(Path.Combine(root, "RPF-ORACLE-CHILD"));
        try
        {
            if (existing)
            {
                CreateRoot();
            }
            else
            {
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    CreateRoot();
                };
                timer.Start();
            }

            var dialog = new OpenFolderDialog
            {
                Title = existing ? "RPF root oracle - existing" : "RPF root oracle - appears after 20 seconds",
                InitialDirectory = parent.FullName,
                RootDirectory = root,
                AddToRecent = false,
            };
            _ = dialog.ShowDialog();
        }
        finally
        {
            timer.Stop();
            parent.Delete(recursive: true);
        }
    }
}
