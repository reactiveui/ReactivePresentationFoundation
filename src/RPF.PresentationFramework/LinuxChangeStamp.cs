// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>
/// Summarizes the modification times of the files a Linux desktop keeps its settings in: the user database of dconf, which GSettings
/// writes, the configuration files of KDE and the settings files of GTK. A desktop without a signal for a changed setting is asked this
/// instead of reading every setting; the answer costs one file system call per file and allocates nothing.
/// </summary>
internal static class LinuxChangeStamp
{
    /// <summary>The time in milliseconds an answer is reused.</summary>
    private const long ReuseInterval = 500;

    /// <summary>The factor that mixes the time of one file into the stamp.</summary>
    private const long Mix = 31;

    /// <summary>The files, relative to the configuration directory.</summary>
    private static readonly string[] Files =
    [
        "dconf/user",
        "gtk-3.0/settings.ini",
        "gtk-4.0/settings.ini",
        "kdeglobals",
        "kcminputrc",
        LinuxDesktopSettings.PlasmaLayout,
        LinuxDesktopSettings.PlasmaShell,
        LinuxDesktopSettings.ActivityConfig,
    ];

    /// <summary>Guards the last answer.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The paths of the files for the directory of the last answer.</summary>
    private static string[]? _paths;

    /// <summary>The directory the paths belong to.</summary>
    private static string? _directory;

    /// <summary>The activity manager state file used for the last answer.</summary>
    private static string? _activityState;

    /// <summary>The last answer.</summary>
    private static long _stamp;

    /// <summary>The time in milliseconds of the last answer; zero before the first.</summary>
    private static long _at;

    /// <summary>Reads the stamp of a configuration directory, reusing an answer that is less than half a second old.</summary>
    /// <param name="directory">The directory of the configuration files of the user.</param>
    /// <param name="activityState">The activity state file, or null for the current session.</param>
    /// <returns>The stamp; it differs after any of the files was written to, created or removed.</returns>
    internal static long Read(string directory, string? activityState = null)
    {
        lock (Gate)
        {
            activityState ??= LinuxDesktopSettings.ActivityState;
            var sameSource = string.Equals(_directory, directory, StringComparison.Ordinal) && string.Equals(_activityState, activityState, StringComparison.Ordinal);
            var now = Math.Max(1, Environment.TickCount64);
            if (_at != 0 && now - _at < ReuseInterval && sameSource)
            {
                return _stamp;
            }

            if (!sameSource || _paths is null)
            {
                _directory = directory;
                _activityState = activityState;
                _paths = new string[Files.Length];
                for (var index = 0; index < Files.Length; index++)
                {
                    _paths[index] = Path.Combine(directory, Files[index]);
                }
            }

            long stamp = 0;
            foreach (var path in _paths)
            {
                stamp = unchecked((stamp * Mix) + File.GetLastWriteTimeUtc(path).Ticks);
            }

            stamp = unchecked((stamp * Mix) + File.GetLastWriteTimeUtc(activityState).Ticks);
            _stamp = stamp;
            _at = now;
            return stamp;
        }
    }
}
