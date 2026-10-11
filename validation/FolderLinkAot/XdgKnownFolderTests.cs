// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Checks XDG user-directory behavior for Windows known-folder identifiers.</summary>
public sealed partial class XdgKnownFolderTests
{
    /// <summary>Exercises native GLib and environment lookup in a fresh isolated Linux process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeMusicEnvironmentOverrideHonorsDisabledHome()
    {
        var mode = Environment.GetEnvironmentVariable("RPF_XDG_MUSIC_OVERRIDE_TEST");
        if (!OperatingSystem.IsLinux() || mode is not ("home" or "independent"))
        {
            Skip.Test("Requires an isolated Linux process with an empty XDG_CONFIG_HOME and RPF_XDG_MUSIC_OVERRIDE_TEST.");
            return;
        }

        const int musicDirectory = 3;
        var configured = NativeMethods.GetUserSpecialDirectory(musicDirectory);
        await Assert.That(configured).IsEqualTo(nint.Zero);
        var supplied = Environment.GetEnvironmentVariable("XDG_MUSIC_DIR");
        await Assert.That(supplied).IsNotNull();
        var home = GtkKnownFolders.ReadUtf8(NativeMethods.GetHomeDirectory());
        await Assert.That(home).IsNotNull();
        await Assert.That(Path.IsPathFullyQualified(supplied!)).IsTrue();
        await Assert.That(Directory.Exists(supplied)).IsTrue();
        var isHome = string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(supplied!)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(home!)), StringComparison.Ordinal);
        await Assert.That(isHome).IsEqualTo(mode == "home");
        var resolved = GtkKnownFolders.Resolve(FileDialogCustomPlaces.Music);
        if (mode == "home")
        {
            await Assert.That(resolved).IsNull();
        }
        else
        {
            await Assert.That(resolved).IsEqualTo(supplied);
        }
    }

    /// <summary>Configured paths take precedence; disabled, malformed and relative values are omitted.</summary>
    /// <param name="identifier">The Windows known-folder identifier.</param>
    /// <param name="expectedDirectory">The corresponding GLib user-directory identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("B4BFCC3A-DB2C-424C-B029-7FE99A87C641", 0)]
    [Arguments("FDD39AD0-238F-46AF-ADB4-6C85480369C7", 1)]
    [Arguments("4BD8D571-6D19-48D3-BE97-422220080E43", 3)]
    [Arguments("33E28130-4E1E-4676-835A-98395C3BC3BB", 4)]
    [Arguments("A63293E8-664E-48DB-A079-DF759E0509F7", 6)]
    [Arguments("18989B1D-99B5-455B-841C-AB7C74E4DDFC", 7)]
    public async Task XdgSettingsControlKnownFolder(string identifier, int expectedDirectory)
    {
        var id = new Guid(identifier);
        var home = Path.Combine(Path.GetTempPath(), "rpf-xdg-home");
        var configured = Path.Combine(home, "Configured");
        var fallback = Path.Combine(home, "Fallback");
        var requested = -1;
        (bool Configured, string? Path) setting = (true, configured);
        (bool Configured, string? Path) GetDirectory(int directory)
        {
            requested = directory;
            return setting;
        }

        string? Resolve() => GtkKnownFolders.ResolveCore(id, null, _ => fallback, getHome: () => home, getXdgDirectory: GetDirectory);
        await Assert.That(Resolve()).IsEqualTo(configured);
        await Assert.That(requested).IsEqualTo(expectedDirectory);
        setting = (true, home + Path.DirectorySeparatorChar);
        await Assert.That(Resolve()).IsNull();
        setting = (true, null);
        await Assert.That(Resolve()).IsNull();
        setting = (true, "relative");
        await Assert.That(Resolve()).IsNull();
        setting = (false, null);
        await Assert.That(Resolve()).IsEqualTo(fallback);
    }

    /// <summary>Profile and Contacts remain separate from the XDG directory rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfileAndContactsDoNotUseXdgDirectoryLookup()
    {
        var home = Path.Combine(Path.GetTempPath(), "rpf-xdg-home");
        var profile = new Guid("5E6C858F-0E22-4760-9AFE-EA3317B67173");
        var calls = 0;
        (bool Configured, string? Path) GetDirectory(int directory)
        {
            calls += directory + 1;
            return (true, home);
        }

        var resolved = GtkKnownFolders.ResolveCore(profile, null, _ => home, getHome: () => home, getXdgDirectory: GetDirectory);
        await Assert.That(resolved).IsEqualTo(home);
        resolved = GtkKnownFolders.ResolveCore(FileDialogCustomPlaces.Contacts.KnownFolder, null, _ => home, getHome: () => home, getXdgDirectory: GetDirectory);
        await Assert.That(resolved).IsEqualTo(Path.Combine(home, "Contacts"));
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Invalid native home bytes do not redirect fallbacks into the managed home alias.</summary>
    /// <param name="identifier">The Windows known-folder identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("B4BFCC3A-DB2C-424C-B029-7FE99A87C641")]
    [Arguments("FDD39AD0-238F-46AF-ADB4-6C85480369C7")]
    [Arguments("4BD8D571-6D19-48D3-BE97-422220080E43")]
    [Arguments("33E28130-4E1E-4676-835A-98395C3BC3BB")]
    [Arguments("A63293E8-664E-48DB-A079-DF759E0509F7")]
    [Arguments("18989B1D-99B5-455B-841C-AB7C74E4DDFC")]
    public async Task InvalidHomeRejectsHomeDerivedFallback(string identifier)
    {
        var id = new Guid(identifier);
        var managedHome = Path.Combine(Path.GetTempPath(), "rpf-replacement-home");
        var fallback = Path.Combine(managedHome, "Folder");
        string GetFolder(Environment.SpecialFolder folder) => folder == Environment.SpecialFolder.UserProfile ? managedHome : fallback;
        string? Resolve(Func<string?> home) => GtkKnownFolders.ResolveCore(id, null, GetFolder, getHome: home, getXdgDirectory: static _ => (false, null));

        await Assert.That(Resolve(static () => null)).IsNull();
        await Assert.That(Resolve(static () => "relative")).IsNull();
        await Assert.That(Resolve(() => managedHome)).IsEqualTo(fallback);
        fallback = Path.Combine($"{managedHome}-other", "Folder");
        await Assert.That(Resolve(static () => null)).IsEqualTo(fallback);
        managedHome = string.Empty;
        await Assert.That(Resolve(static () => null)).IsNull();
    }

    /// <summary>Absolute overrides are validated before managed fallback; relative overrides are ignored.</summary>
    /// <param name="identifier">The Windows known-folder identifier.</param>
    /// <param name="expectedDirectory">The corresponding GLib user-directory identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("B4BFCC3A-DB2C-424C-B029-7FE99A87C641", 0)]
    [Arguments("FDD39AD0-238F-46AF-ADB4-6C85480369C7", 1)]
    [Arguments("4BD8D571-6D19-48D3-BE97-422220080E43", 3)]
    [Arguments("33E28130-4E1E-4676-835A-98395C3BC3BB", 4)]
    [Arguments("A63293E8-664E-48DB-A079-DF759E0509F7", 6)]
    [Arguments("18989B1D-99B5-455B-841C-AB7C74E4DDFC", 7)]
    public async Task EnvironmentOverridesAreValidated(string identifier, int expectedDirectory)
    {
        var id = new Guid(identifier);
        var home = Path.Combine(Path.GetTempPath(), "rpf-xdg-env-home");
        var fallback = Path.Combine(home, "Fallback");
        var independent = Path.Combine(Path.GetTempPath(), "rpf-xdg-env-independent");
        var requested = -1;
        var environmentCalls = 0;
        (bool Configured, string? Path) setting = (false, null);
        (bool IsAbsolute, string? Path) environment = (true, null);
        (bool IsAbsolute, string? Path) GetEnvironment(int directory)
        {
            requested = directory;
            environmentCalls++;
            return environment;
        }

        string? Resolve() => GtkKnownFolders.ResolveCore(
            id,
            null,
            _ => fallback,
            getHome: () => home,
            getXdgDirectory: _ => setting,
            getXdgEnvironment: GetEnvironment);

        await Assert.That(Resolve()).IsNull();
        await Assert.That(requested).IsEqualTo(expectedDirectory);
        environment = (true, home);
        await Assert.That(Resolve()).IsNull();
        environment = (true, home + Path.DirectorySeparatorChar);
        await Assert.That(Resolve()).IsNull();
        environment = (true, Path.Combine(home, "."));
        await Assert.That(Resolve()).IsNull();
        environment = (true, independent);
        await Assert.That(Resolve()).IsEqualTo(independent);
        environment = (false, null);
        await Assert.That(Resolve()).IsEqualTo(fallback);
        var before = environmentCalls;
        setting = (true, fallback);
        await Assert.That(Resolve()).IsEqualTo(fallback);
        await Assert.That(environmentCalls).IsEqualTo(before);
    }

    /// <summary>Absolute native environment bytes must be valid UTF-8, while relative values are ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeEnvironmentValuesRejectInvalidAbsoluteBytes()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("GLib path validation requires Linux.");
            return;
        }

        var missing = GtkKnownFolders.ReadXdgEnvironmentValue(0);
        await Assert.That(missing.IsAbsolute).IsFalse();
        var invalid = ReadEnvironment([0x2f, 0xff, 0]);
        await Assert.That(invalid.IsAbsolute).IsTrue();
        await Assert.That(invalid.Path).IsNull();
        var relative = ReadEnvironment([0x61, 0xff, 0]);
        await Assert.That(relative.IsAbsolute).IsFalse();
        var valid = ReadEnvironment([0x2f, 0xc3, 0xa9, 0]);
        await Assert.That(valid.IsAbsolute).IsTrue();
        await Assert.That(valid.Path).IsEqualTo("/é");
    }

    /// <summary>Pins a NUL-terminated native environment value.</summary>
    /// <param name="bytes">The bytes to inspect.</param>
    /// <returns>The parsed override.</returns>
    private static unsafe (bool IsAbsolute, string? Path) ReadEnvironment(byte[] bytes)
    {
        fixed (byte* address = bytes)
        {
            return GtkKnownFolders.ReadXdgEnvironmentValue((nint)address);
        }
    }

    /// <summary>Reads native GLib settings for the isolated process check.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads GLib's actual configured directory without injecting a resolver.</summary>
        /// <param name="directory">The GLib user-directory identifier.</param>
        /// <returns>The borrowed native path.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_special_dir")]
        internal static partial nint GetUserSpecialDirectory(int directory);

        /// <summary>Reads GLib's actual home path for the disabled-directory comparison.</summary>
        /// <returns>The borrowed native home path.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_home_dir")]
        internal static partial nint GetHomeDirectory();
    }
}
