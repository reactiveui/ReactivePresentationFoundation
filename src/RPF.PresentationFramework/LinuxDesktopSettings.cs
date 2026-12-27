// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows;

/// <summary>Reads the settings of the running Linux desktop: GSettings, the configuration files of KDE and the settings file of GTK.</summary>
internal sealed class LinuxDesktopSettings : ILinuxSettings, ILinuxChangeStamp
{
    /// <summary>The Plasma layout containing desktop and panel configurations.</summary>
    internal const string PlasmaLayout = "plasma-org.kde.plasma.desktop-appletsrc";

    /// <summary>The Plasma shell migration record.</summary>
    internal const string PlasmaShell = "plasmashellrc";

    /// <summary>The legacy activity manager settings.</summary>
    internal const string ActivityConfig = "kactivitymanagerdrc";

    /// <summary>The variable that names the desktop the session runs.</summary>
    private const string DesktopVariable = "XDG_CURRENT_DESKTOP";

    /// <summary>The variable KDE sets in its sessions.</summary>
    private const string KdeSessionVariable = "KDE_FULL_SESSION";

    /// <summary>The variable that names the directory of the configuration files of the user.</summary>
    private const string ConfigVariable = "XDG_CONFIG_HOME";

    /// <summary>The group of the GTK settings file that holds the settings.</summary>
    private const string GtkGroup = "Settings";

    /// <summary>The time in milliseconds a settings file is trusted before its modification time is looked at again.</summary>
    private const long RecheckInterval = 1000;

    /// <summary>The names of the desktops whose GSettings the user has not necessarily changed but which keep their defaults in the schemas.</summary>
    private static readonly string[] SchemaDefaultDesktops = ["GNOME", "Unity", "Pantheon", "Budgie"];

    /// <summary>The GTK settings files, the one of GTK 3 first.</summary>
    private static readonly string[] GtkFiles = ["gtk-3.0/settings.ini", "gtk-4.0/settings.ini"];

    /// <summary>Guards the caches.</summary>
    private readonly Lock _gate = new();

    /// <summary>The schemas that were opened; null for a schema that is not installed.</summary>
    private readonly Dictionary<string, GSettingsValues?> _schemas = [with(StringComparer.Ordinal)];

    /// <summary>The settings files that were read.</summary>
    private readonly Dictionary<string, CachedFile> _files = [with(StringComparer.Ordinal)];

    /// <summary>The directory of the configuration files.</summary>
    private readonly string _configDirectory;

    /// <summary>The path to the active Plasma user's persisted activity.</summary>
    private readonly string _activityState;

    /// <summary>Whether the schemas hold the settings of the desktop with their defaults.</summary>
    private readonly bool _readSchemaDefaults = DesktopNamesContain(SchemaDefaultDesktops);

    /// <summary>Initializes a new instance of the <see cref="LinuxDesktopSettings"/> class for this session.</summary>
    internal LinuxDesktopSettings()
        : this(FindConfigDirectory(), ActivityState, DesktopNamesContain(["KDE"]) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(KdeSessionVariable)))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinuxDesktopSettings"/> class for a specific desktop.</summary>
    /// <param name="configurationDirectory">The desktop's XDG configuration directory.</param>
    /// <param name="activityState">The absolute path to the activity manager state file.</param>
    /// <param name="isKde">Whether to prefer KDE settings.</param>
    internal LinuxDesktopSettings(string configurationDirectory, string activityState, bool isKde)
    {
        _configDirectory = configurationDirectory;
        _activityState = activityState;
        IsKde = isKde;
    }

    /// <inheritdoc/>
    public bool IsKde { get; }

    /// <inheritdoc/>
    public int? PlasmaIconSize
    {
        get
        {
            const string activityKey = "currentActivity";
            const string main = "main";
            var activity = ReadFile(_activityState).Get(main, activityKey) ?? ReadFile(ActivityConfig).Get(main, activityKey);
            var migrations = ReadFile(PlasmaShell).Get("Updates", "performed");
            return ReadFile(PlasmaLayout).PlasmaIconSize(activity, migrations?.Contains("maintain_max_icon_size.js", StringComparison.Ordinal) == true);
        }
    }

    /// <inheritdoc/>
    public long ChangeStamp => LinuxChangeStamp.Read(_configDirectory, _activityState);

    /// <summary>Gets the current activity manager state file outside the configuration directory.</summary>
    internal static string ActivityState { get; } = Path.Combine(
        Environment.GetEnvironmentVariable("XDG_STATE_HOME") is { Length: > 0 } state && Path.IsPathRooted(state)
            ? state
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "state"),
        "kactivitymanagerdstaterc");

    /// <inheritdoc/>
    public string? ReadGSetting(string schema, string key)
    {
        GSettingsValues? values;
        lock (_gate)
        {
            ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_schemas, schema, out var exists);
            if (!exists)
            {
                slot = GSettingsValues.Open(schema);
            }

            values = slot;
        }

        return values?.Read(key, userOnly: !_readSchemaDefaults);
    }

    /// <inheritdoc/>
    public string? ReadKdeSetting(string file, string group, string key) => ReadFile(file).Get(group, key);

    /// <inheritdoc/>
    public string? ReadGtkSetting(string key)
    {
        foreach (var file in GtkFiles)
        {
            if (ReadFile(file).Get(GtkGroup, key) is { } value)
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>Finds the directory of the configuration files of the user.</summary>
    /// <returns>The directory; the .config directory of the home directory when the variable is not set.</returns>
    internal static string FindConfigDirectory()
    {
        var configured = Environment.GetEnvironmentVariable(ConfigVariable);
        return configured is { Length: > 0 } && Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
    }

    /// <summary>Checks whether the current desktop is one of the named ones.</summary>
    /// <param name="names">The names, as they appear in the colon-separated list of the variable.</param>
    /// <returns>True when the desktop is one of them.</returns>
    private static bool DesktopNamesContain(string[] names)
    {
        if (Environment.GetEnvironmentVariable(DesktopVariable) is not { Length: > 0 } desktops)
        {
            return false;
        }

        foreach (var desktop in desktops.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var name in names)
            {
                if (desktop.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Reads and parses a settings file.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The settings; empty when the file cannot be read.</returns>
    private static DesktopIniFile Load(string path)
    {
        try
        {
            return DesktopIniFile.Parse(File.ReadAllText(path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A file that is being rewritten or is not readable has no settings for now; the next read tries again.
            return DesktopIniFile.Empty;
        }
    }

    /// <summary>Reads a settings file of the configuration directory, again when it changed.</summary>
    /// <param name="relativePath">The path in the configuration directory.</param>
    /// <returns>The settings; empty when the file is not there or cannot be read.</returns>
    private DesktopIniFile ReadFile(string relativePath)
    {
        lock (_gate)
        {
            var now = Environment.TickCount64;
            var signal = ChangeStamp;
            if (_files.TryGetValue(relativePath, out var cached) && now - cached.CheckedAt < RecheckInterval && cached.Signal == signal)
            {
                return cached.File;
            }

            var path = Path.Combine(_configDirectory, relativePath);
            var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
            if (cached is not null && cached.Stamp == stamp)
            {
                _files[relativePath] = cached with { CheckedAt = now, Signal = signal };
                return cached.File;
            }

            var file = stamp == DateTime.MinValue ? DesktopIniFile.Empty : Load(path);
            _files[relativePath] = new(file, stamp, now, signal);
            return file;
        }
    }

    /// <summary>A settings file that was read.</summary>
    /// <param name="File">The settings.</param>
    /// <param name="Stamp">The modification time the settings were read at; the minimum time when the file did not exist.</param>
    /// <param name="CheckedAt">The time in milliseconds the modification time was last looked at.</param>
    /// <param name="Signal">The change stamp of the settings places at that time.</param>
    private sealed record CachedFile(DesktopIniFile File, DateTime Stamp, long CheckedAt, long Signal);
}
