// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>Lists the directories in which the platform keeps Hunspell dictionaries.</summary>
internal static class SpellDictionaryDirectories
{
    /// <summary>The name of the environment variable that lists the data directories on Linux.</summary>
    private const string DataDirectoriesVariable = "XDG_DATA_DIRS";

    /// <summary>The name of the directory that holds Hunspell dictionaries inside a data directory.</summary>
    private const string HunspellDirectory = "hunspell";

    /// <summary>The data directories that are searched when the environment does not list any.</summary>
    private const string DefaultDataDirectories = "/usr/local/share:/usr/share";

    /// <summary>Lists the directories to search, in the order of their precedence.</summary>
    /// <param name="added">The directories an application added, which come first.</param>
    /// <returns>The directories.</returns>
    internal static List<string> Enumerate(IReadOnlyList<string> added)
    {
        var directories = new List<string>(added);
        if (OperatingSystem.IsLinux())
        {
            AddLinux(directories);
        }
        else if (OperatingSystem.IsMacOS())
        {
            AddMacOS(directories);
        }

        return directories;
    }

    /// <summary>Adds the directories of Linux.</summary>
    /// <param name="directories">The list to add to.</param>
    private static void AddLinux(List<string> directories)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 0)
        {
            directories.Add(Path.Combine(home, ".local", "share", HunspellDirectory));
        }

        var dataDirectories = Environment.GetEnvironmentVariable(DataDirectoriesVariable);
        foreach (var directory in (string.IsNullOrEmpty(dataDirectories) ? DefaultDataDirectories : dataDirectories).Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            directories.Add(Path.Combine(directory, HunspellDirectory));
        }

        directories.Add("/usr/share/myspell");
        directories.Add("/usr/share/myspell/dicts");
    }

    /// <summary>Adds the directories of macOS.</summary>
    /// <param name="directories">The list to add to.</param>
    private static void AddMacOS(List<string> directories)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 0)
        {
            directories.Add(Path.Combine(home, "Library", "Spelling"));
        }

        directories.Add("/Library/Spelling");
    }
}
