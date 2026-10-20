// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UserControlParity;

/// <summary>Renders every catalog control to a PNG file using the active backend.</summary>
public static class Program
{
    /// <summary>Runs the snapshot run and prints one line per written file.</summary>
    /// <param name="args">The output directory, followed by optional filters of control names.</param>
    /// <returns>The process exit code.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        var outputDirectory = args.Length > 0 ? args[0] : "snapshots";
        var filter = args.Skip(1).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(outputDirectory);
        var written = 0;
        var thread = new Thread(() =>
        {
            foreach (var entry in Catalog.Entries)
            {
                if (filter.Count > 0 && !filter.Contains(entry.Name))
                {
                    continue;
                }

                var host = new Border
                {
                    Width = entry.Width,
                    Height = entry.Height,
                    Background = Brushes.White,
                    Child = entry.Create(),
                };
                host.Measure(new Size(entry.Width, entry.Height));
                host.Arrange(new Rect(0, 0, entry.Width, entry.Height));
                var path = Path.Combine(outputDirectory, entry.Name + ".png");
                Snapshot.Write(host, (int)entry.Width, (int)entry.Height, path);
                Console.WriteLine($"SNAPSHOT {Snapshot.BackendName} {entry.Name} {path}");
                written++;
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        thread.Join();
        Console.WriteLine($"SNAPSHOT-COUNT {Snapshot.BackendName} {written}");
        return written > 0 ? 0 : 1;
    }
}
