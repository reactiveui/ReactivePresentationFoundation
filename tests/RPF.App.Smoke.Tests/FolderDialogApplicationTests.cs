// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml.Linq;

namespace RPF.App.Smoke.Tests;

/// <summary>Checks the dashboard folder lab with a real native chooser.</summary>
[NotInParallel]
public sealed class FolderDialogApplicationTests
{
    /// <summary>The dashboard application path variable.</summary>
    private const string ApplicationVariable = "RPF_FOLDER_LAB_APP";

    /// <summary>The mixed path and known-folder scenario.</summary>
    private const string MixedPlacesScenario = "mixed-places";

    /// <summary>The Linux instrumented application requirement.</summary>
    private const string LinuxApplicationRequirement = "Run the instrumented folder lab on Linux with RPF_FOLDER_LAB_APP.";

    /// <summary>The optional accessibility client path.</summary>
    private const string AccessibilityClientVariable = "RPF_FOLDER_LAB_ATSPI_CLIENT";

    /// <summary>The optional literal custom-places fixture.</summary>
    private const string CustomPlacesVariable = "RPF_FOLDER_LAB_CUSTOM_PLACES_ROOT";

    /// <summary>The expected Contacts shortcut variable.</summary>
    private const string ContactsVariable = "RPF_FOLDER_LAB_EXPECT_CONTACTS";

    /// <summary>The expected Videos shortcut variable.</summary>
    private const string VideosVariable = "RPF_FOLDER_LAB_EXPECT_VIDEOS";

    /// <summary>The private XDG configuration directory name.</summary>
    private const string ConfigDirectory = "config";

    /// <summary>The XDG user-directory configuration file.</summary>
    private const string UserDirectoriesFile = "user-dirs.dirs";

    /// <summary>The valid UTF-8 filename that an invalid byte would otherwise alias.</summary>
    private const string ReplacementName = "bad\ufffdname";

    /// <summary>The invalid native Downloads path scenario.</summary>
    private const string InvalidDownloadsScenario = "downloads-invalid";

    /// <summary>The profile name that invalid native bytes would otherwise alias.</summary>
    private const string ReplacementProfile = "bad\ufffdprofile";

    /// <summary>The invalid native profile scenario.</summary>
    private const string InvalidProfileScenario = "profile-invalid";

    /// <summary>The invalid native Contacts scenario.</summary>
    private const string InvalidContactsScenario = "contacts-invalid";

    /// <summary>The invalid-home Music fallback scenario.</summary>
    private const string InvalidMusicScenario = "music-invalid";

    /// <summary>The independent Music path with invalid home scenario.</summary>
    private const string IndependentMusicScenario = "music-independent";

    /// <summary>The invalid absolute Music environment override scenario.</summary>
    private const string InvalidMusicEnvironmentScenario = "music-env-invalid";

    /// <summary>The invalid relative Music environment override scenario.</summary>
    private const string RelativeMusicEnvironmentScenario = "music-env-relative";

    /// <summary>The disabled Music environment override scenario.</summary>
    private const string HomeMusicEnvironmentScenario = "music-env-home";

    /// <summary>The valid independent Music environment override scenario.</summary>
    private const string ValidMusicEnvironmentScenario = "music-env-valid";

    /// <summary>The filename an invalid Music override would otherwise alias.</summary>
    private const string ReplacementMusic = "bad\ufffdMusic";

    /// <summary>The optional Music directory environment override.</summary>
    private const string MusicDirectoryVariable = "XDG_MUSIC_DIR";

    /// <summary>The invalid Music shortcut witness variable.</summary>
    private const string InvalidMusicVariable = "RPF_FOLDER_LAB_EXPECT_INVALID_MUSIC";

    /// <summary>The independent Music shortcut witness variable.</summary>
    private const string IndependentMusicVariable = "RPF_FOLDER_LAB_EXPECT_INDEPENDENT_MUSIC";

    /// <summary>The conventional Music directory name.</summary>
    private const string MusicDirectory = "Music";

    /// <summary>The independent Music fixture directory name.</summary>
    private const string IndependentMusicDirectory = "independent-music";

    /// <summary>The conventional Contacts directory name.</summary>
    private const string ContactsDirectory = "Contacts";

    /// <summary>The probe's launcher witness.</summary>
    private const string LauncherWitness = "launcher=True";

    /// <summary>The probe's accepted-result witness.</summary>
    private const string AcceptedWitness = "native-cancel=False";

    /// <summary>The probe's cancellation witness.</summary>
    private const string CancelledWitness = "native-cancel=True";

    /// <summary>The probe's selected-folder result marker.</summary>
    private const string ResultMarker = "result=Selected folders:";

    /// <summary>The probe's safe native names witness.</summary>
    private const string NativeSafeNamesWitness = "native-safe-names=True";

    /// <summary>The native chooser was observed.</summary>
    private const string NativeChooserWitness = "gtk-native-seen=True";

    /// <summary>The event displayed the accepted native selection.</summary>
    private const string NativeAttemptWitness = "native-last-attempt=True";

    /// <summary>Instructions for tests requiring the instrumented Linux application.</summary>
    private const string LinuxProbeRequired = "Run the instrumented folder lab on Linux.";

    /// <summary>The probe's single folder callback witness.</summary>
    private const string SingleAttemptWitness = "FolderOk attempts: 1";

    /// <summary>The first test folder name.</summary>
    private const string FirstFolder = "First";

    /// <summary>The optional interactive multiple-selection directory.</summary>
    private const string MultiRootVariable = "RPF_FOLDER_LAB_MULTI_ROOT";

    /// <summary>The optional directory for the final-row toggle scenario.</summary>
    private const string ToggleRootVariable = "RPF_FOLDER_LAB_TOGGLE_ROOT";

    /// <summary>The optional directory for the cleared final-row scenario.</summary>
    private const string ClearedRootVariable = "RPF_FOLDER_LAB_CLEARED_ROOT";

    /// <summary>The optional root for the unreadable-folder scenario.</summary>
    private const string DeniedRootVariable = "RPF_FOLDER_LAB_DENIED_ROOT";

    /// <summary>The optional invalid-folder fixture root.</summary>
    private const string InvalidRootVariable = "RPF_FOLDER_LAB_INVALID_ROOT";

    /// <summary>The lab displays the localized invalid-folder warning and returns to the chooser.</summary>
    /// <param name="french">Whether to select French instead of English.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FolderLabShowsLocalizedInvalidWarning(bool french, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxApplicationRequirement);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-warning-lab-");
        try
        {
            _ = root.CreateSubdirectory("child");
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: ((root.FullName, french), null, null, false, null, null, null));
            await Assert.That(contents).Contains("invalid-warning=True");
            await Assert.That(contents).Contains(CancelledWitness);
            await Assert.That(contents).Contains("FolderOk attempts: 0");
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Opens the lab and checks the result after cancelling its native chooser.</summary>
    /// <param name="implicitOwner">Whether to use the parameterless dialog overload.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FolderLabReportsNativeCancellation(bool implicitOwner, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (application is null)
        {
            Skip.Test("Publish the dashboard with the folder lab probe and set RPF_FOLDER_LAB_APP.");
            return;
        }

        var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, implicitOwner, null, null, null));
        await Assert.That(contents).Contains($"implicit-owner={implicitOwner}");
        await Assert.That(contents).Contains(LauncherWitness);
        await Assert.That(contents).Contains("automation-names=True");
        await Assert.That(contents).Contains("safe-names=True");
        await Assert.That(contents).Contains("reset=True");
        await Assert.That(contents).Contains("invalid-attempts-reset=True");
        await Assert.That(contents).Contains(CancelledWitness);
        await Assert.That(contents).Contains("cancelled-state=True");
        if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable(AccessibilityClientVariable) is null)
        {
            await Assert.That(contents).Contains("reopened=True");
            await Assert.That(contents).Contains("reset-last=True");
        }

        if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable(AccessibilityClientVariable) is not null)
        {
            await Assert.That(contents).Contains("rpf-accessible=True").Because(contents);
            await Assert.That(contents).Contains("gtk-accessible=True").Because(contents);
        }

        await Assert.That(contents).Contains("FolderOk attempts: 0");
        await Assert.That(!OperatingSystem.IsLinux() || contents.Contains(NativeChooserWitness, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The showcase opens and resets a dialog whose custom-place collection is null.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabOpensWithNullCustomPlaces(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, false, null, null, "null-places"));
        await Assert.That(contents).Contains("null-places=True").Because(contents);
        await Assert.That(contents).Contains(CancelledWitness);
        await Assert.That(contents).Contains("reopened=True");
        await Assert.That(contents).Contains("reset-last=True");
    }

    /// <summary>Checks that configured literal places reach the native chooser in order.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabShowsOrderedCustomPlaces(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxApplicationRequirement);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-places-lab-");
        try
        {
            _ = root.CreateSubdirectory("First");
            _ = root.CreateSubdirectory("Second 日本語");
            _ = root.CreateSubdirectory("Third");
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, root.FullName, false, null, null, null));
            await Assert.That(contents).Contains("custom-places=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks path-known-path editor entries against GTK's shortcut API, then cancels.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabShowsMixedOrderedCustomPlaces(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxApplicationRequirement);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-mixed-places-lab-");
        try
        {
            _ = root.CreateSubdirectory("First");
            _ = root.CreateSubdirectory("Third 日本語");
            _ = root.CreateSubdirectory(ConfigDirectory);
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, root.FullName, false, null, root.FullName, MixedPlacesScenario));
            await Assert.That(contents).Contains("custom-places=True").Because(contents);
            await Assert.That(contents).Contains("probe-cancelled=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness).Because(contents);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Accepts a Unicode folder through AT-SPI while both bridges are active.</summary>
    /// <param name="french">Whether to use the French chooser label.</param>
    /// <param name="veto">Whether to reject the first attempt and retry.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task FolderLabAcceptsAccessibleEntryWithBothBridges(bool french, bool veto, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null || Environment.GetEnvironmentVariable(AccessibilityClientVariable) is null)
        {
            Skip.Test("Run the instrumented Linux folder lab with an AT-SPI client and accessibility bus.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-accessible-lab-");
        try
        {
            var selected = root.CreateSubdirectory("a 日本語 100%").FullName;
            var contents = await RunFolderLabAsync(application, null, cancellationToken, vetoOnce: veto, fixtures: (null, (root.FullName, french), null, false, null, null, null));
            await Assert.That(contents).Contains("rpf-accessible=True").Because(contents);
            await Assert.That(contents).Contains("gtk-accessible=True").Because(contents);
            await Assert.That(contents).Contains("accessible-activated=True").Because(contents);
            await Assert.That(contents).Contains("responses=1@").Because(contents);
            await Assert.That(contents).Contains("focus=-6,default=1").Because(contents);
            await Assert.That(contents).Contains("probe-cancelled=False").Because(contents);
            await Assert.That(contents).Contains(NativeAttemptWitness).Because(contents);
            await Assert.That(contents).Contains(NativeSafeNamesWitness).Because(contents);
            await Assert.That(contents).Contains(veto ? "FolderOk attempts: 2" : SingleAttemptWitness).Because(contents);
            if (veto)
            {
                await Assert.That(contents).Contains("veto-displayed=True").Because(contents);
            }

            await Assert.That(contents).Contains($"{ResultMarker}{Environment.NewLine}{selected}").Because(contents);
            await VerifyRecentItems(selected);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>The folder lab accepts an existing unreadable folder through GTK.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabAcceptsUnreadableFolder(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test("Run the instrumented folder lab on Linux as an unprivileged user.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-lab-denied-");
        var folder = Directory.CreateDirectory(Path.Combine(root.FullName, "unreadable"));
        try
        {
            File.SetUnixFileMode(folder.FullName, UnixFileMode.None);
            try
            {
                using var entries = Directory.EnumerateFileSystemEntries(folder.FullName).GetEnumerator();
                Skip.Test("The current user can bypass directory permissions.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                // Confirm that this process is subject to directory permissions.
            }

            var contents = await RunFolderLabAsync(application, null, cancellationToken, root.FullName);
            await Assert.That(contents).Contains(LauncherWitness);
            await Assert.That(contents).Contains("denied-alert=False");
            await Assert.That(contents).Contains($"Selected folders:{Environment.NewLine}{folder.FullName}");
            await Assert.That(contents).Contains(NativeChooserWitness);
            await Assert.That(contents).Contains(SingleAttemptWitness);
        }
        finally
        {
            File.SetUnixFileMode(folder.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            root.Delete(recursive: true);
        }
    }

    /// <summary>The follow-links option controls the result and FolderOk selection.</summary>
    /// <param name="followLinks">Whether the chooser resolves the selected link.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FolderLabFollowsSelectedLinkWhenEnabled(bool followLinks, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-lab-link-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target")).FullName;
            var link = Path.Combine(root.FullName, "unreadable");
            _ = Directory.CreateSymbolicLink(link, target);
            var contents = await RunFolderLabAsync(application, null, cancellationToken, root.FullName, fixtures: (null, null, null, false, followLinks, null, null));
            var expected = followLinks ? target : link;
            await Assert.That(contents).Contains($"Selected folders:{Environment.NewLine}{expected}");
            await Assert.That(contents).Contains(NativeAttemptWitness);
            await Assert.That(contents).Contains(NativeChooserWitness);
            await Assert.That(contents).Contains(SingleAttemptWitness);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>The Contacts preset installs the profile Contacts directory in the GTK chooser.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabShowsContactsShortcut(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var profile = Directory.CreateTempSubdirectory("rpf-folder-lab-profile-");
        try
        {
            _ = Directory.CreateDirectory(Path.Combine(profile.FullName, ContactsDirectory));
            var contents = await RunFolderLabAsync(application, null, cancellationToken, profileRoot: profile.FullName);
            await Assert.That(contents).Contains(LauncherWitness);
            await Assert.That(contents).Contains("contacts-shortcut=True");
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>The Videos preset uses the configured XDG Videos directory.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabShowsVideosShortcut(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var profile = Directory.CreateTempSubdirectory("rpf-folder-lab-videos-");
        try
        {
            _ = profile.CreateSubdirectory("My Videos");
            var config = profile.CreateSubdirectory(ConfigDirectory);
            await File.WriteAllTextAsync(Path.Combine(config.FullName, UserDirectoriesFile), "XDG_VIDEOS_DIR=\"$HOME/My Videos\"\n", cancellationToken);
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, false, null, profile.FullName, null));
            await Assert.That(contents).Contains("videos-shortcut=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>An XDG-disabled Videos directory does not use the conventional fallback.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabOmitsDisabledVideosShortcut(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var profile = Directory.CreateTempSubdirectory("rpf-folder-lab-disabled-videos-");
        try
        {
            _ = profile.CreateSubdirectory("Videos");
            var config = profile.CreateSubdirectory(ConfigDirectory);
            await File.WriteAllTextAsync(Path.Combine(config.FullName, UserDirectoriesFile), "XDG_VIDEOS_DIR=\"$HOME/\"\n", cancellationToken);
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, false, null, profile.FullName, "videos-disabled"));
            await Assert.That(contents).Contains("videos-omitted=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>The profile preset offers the configured user profile directory.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabShowsProfileShortcut(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var profile = Directory.CreateTempSubdirectory("rpf-folder-lab-profile-shortcut-");
        try
        {
            var contents = await RunFolderLabAsync(application, null, cancellationToken, profileRoot: profile.FullName, fixtures: (null, null, null, false, null, null, "profile"));
            await Assert.That(contents).Contains("profile-shortcut=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>Invalid native path bytes cannot select replacement-character aliases.</summary>
    /// <param name="scenario">The known-folder scenario to exercise.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(InvalidProfileScenario)]
    [Arguments(InvalidContactsScenario)]
    [Arguments(InvalidMusicScenario)]
    [Arguments(IndependentMusicScenario)]
    [Arguments(InvalidMusicEnvironmentScenario)]
    [Arguments(RelativeMusicEnvironmentScenario)]
    public async Task FolderLabOmitsInvalidHomeShortcut(string scenario, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-lab-invalid-home-");
        try
        {
            _ = root.CreateSubdirectory(ConfigDirectory);
            _ = root.CreateSubdirectory(Path.Combine(ReplacementProfile, ContactsDirectory));
            _ = root.CreateSubdirectory(Path.Combine(ReplacementProfile, MusicDirectory));
            _ = root.CreateSubdirectory(IndependentMusicDirectory);
            _ = root.CreateSubdirectory(ReplacementMusic);
            _ = root.CreateSubdirectory(MusicDirectory);
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, false, null, root.FullName, scenario));
            var witness = scenario is IndependentMusicScenario or RelativeMusicEnvironmentScenario or ValidMusicEnvironmentScenario ? "independent-music=True" : "invalid-home-omitted=True";
            await Assert.That(contents).Contains(witness).Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            await DeleteInvalidNativeHomeAsync(root.FullName);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Home disables an environment Music shortcut while an independent path remains available.</summary>
    /// <param name="disabled">Whether the override points to home.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public Task FolderLabHonorsMusicEnvironmentOverride(bool disabled, CancellationToken cancellationToken) =>
        FolderLabOmitsInvalidHomeShortcut(disabled ? HomeMusicEnvironmentScenario : ValidMusicEnvironmentScenario, cancellationToken);

    /// <summary>The Downloads preset uses the configured XDG Downloads directory.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabShowsDownloadsShortcut(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var profile = Directory.CreateTempSubdirectory("rpf-folder-lab-downloads-");
        try
        {
            _ = profile.CreateSubdirectory("My Downloads");
            var config = profile.CreateSubdirectory(ConfigDirectory);
            await File.WriteAllTextAsync(Path.Combine(config.FullName, UserDirectoriesFile), "XDG_DOWNLOAD_DIR=\"$HOME/My Downloads\"\n", cancellationToken);
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, false, null, profile.FullName, "downloads"));
            await Assert.That(contents).Contains("downloads-shortcut=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>A disabled or unrepresentable Downloads directory does not become a misleading shortcut.</summary>
    /// <param name="invalidUtf8">Whether to use an invalid native filename.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FolderLabOmitsDisabledDownloadsShortcut(bool invalidUtf8, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test(LinuxProbeRequired);
            return;
        }

        var profile = Directory.CreateTempSubdirectory("rpf-folder-lab-disabled-downloads-");
        try
        {
            var config = profile.CreateSubdirectory(ConfigDirectory);
            if (invalidUtf8)
            {
                _ = profile.CreateSubdirectory(ReplacementName);
                byte[] configBytes = [.. "XDG_DOWNLOAD_DIR=\"$HOME/bad"u8, 0xff, .. "name\"\n"u8];
                await File.WriteAllBytesAsync(Path.Combine(config.FullName, UserDirectoriesFile), configBytes, cancellationToken);
            }
            else
            {
                await File.WriteAllTextAsync(Path.Combine(config.FullName, UserDirectoriesFile), "XDG_DOWNLOAD_DIR=\"$HOME/\"\n", cancellationToken);
            }

            var shortcut = invalidUtf8 ? InvalidDownloadsScenario : "downloads-disabled";
            var contents = await RunFolderLabAsync(application, null, cancellationToken, fixtures: (null, null, null, false, null, profile.FullName, shortcut));
            await Assert.That(contents).Contains("downloads-omitted=True").Because(contents);
            await Assert.That(contents).Contains(CancelledWitness);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>Verifies both folders selected in the native chooser reach the laboratory.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabReportsNativeMultipleSelection(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        var root = Environment.GetEnvironmentVariable(MultiRootVariable);
        if (application is null || root is null)
        {
            Skip.Test("Set RPF_FOLDER_LAB_APP and RPF_FOLDER_LAB_MULTI_ROOT for interactive native selection.");
            return;
        }

        var first = Path.Combine(root, FirstFolder);
        var second = Path.Combine(root, "Second");
        await Assert.That(Directory.Exists(first)).IsTrue();
        await Assert.That(Directory.Exists(second)).IsTrue();
        var contents = await RunFolderLabAsync(application, root, cancellationToken);
        await Assert.That(contents).Contains(LauncherWitness);
        await Assert.That(contents).Contains(AcceptedWitness);
        await Assert.That(contents).Contains(NativeSafeNamesWitness);
        await Assert.That(contents).Contains(SingleAttemptWitness);
        if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_REOPEN_ACCEPTED") == "1")
        {
            await Assert.That(contents).Contains("reopened-accepted=True");
            await Assert.That(contents).Contains($"{Environment.NewLine}veto-displayed=False{Environment.NewLine}");
            if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_RESET_AFTER_REOPEN") == "1")
            {
                await Assert.That(contents).Contains("reset-handler-retained=True");
                await Assert.That(contents).Contains("reset-veto-displayed=True");
            }
        }

        var marker = $"{ResultMarker}{Environment.NewLine}";
        await Assert.That(contents).Contains(marker);
        var selected = contents[(contents.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        await Assert.That(selected).IsEquivalentTo([first, second]);
        await VerifyRecentItems(first, second);
    }

    /// <summary>Checks that a vetoed selection can be accepted on retry in the same chooser.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabRetriesAfterFirstVeto(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        var root = Environment.GetEnvironmentVariable(MultiRootVariable);
        if (!OperatingSystem.IsLinux() || application is null || root is null || Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_AUTO_MULTI") != "1")
        {
            Skip.Test("Run the instrumented Linux folder lab with a two-folder automatic selection fixture.");
            return;
        }

        var contents = await RunFolderLabAsync(application, root, cancellationToken, vetoOnce: true);
        await Assert.That(contents).Contains("gtk-multiple-owner=True");
        await Assert.That(contents).Contains("gtk-multiple-cancelled=True");
        await Assert.That(contents).Contains("gtk-multiple-entered-cancelled=True");
        await Assert.That(contents).Contains("gtk-multiple-pending=0");
        await Assert.That(contents).Contains(LauncherWitness);
        await Assert.That(contents).Contains(AcceptedWitness);
        await Assert.That(contents).Contains("FolderOk attempts: 2");
        await Assert.That(contents).Contains($"{Environment.NewLine}veto-displayed=True{Environment.NewLine}");
        await Assert.That(contents).Contains("last-attempt=Last FolderOk: allowed");
        await Assert.That(contents).Contains(NativeAttemptWitness);
        await Assert.That(contents).Contains(NativeSafeNamesWitness);
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_REOPEN_ACCEPTED") == "1")
        {
            await Assert.That(contents).Contains("reopened-accepted=True");
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_RESET_AFTER_REOPEN") == "1")
        {
            await Assert.That(contents).Contains("reset-handler-retained=True");
            await Assert.That(contents).Contains("reset-veto-displayed=True");
        }

        var marker = $"{ResultMarker}{Environment.NewLine}";
        await Assert.That(contents).Contains(marker);
        var selected = contents[(contents.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        await Assert.That(selected).IsEquivalentTo([Path.Combine(root, FirstFolder), Path.Combine(root, "Second")]);
    }

    /// <summary>Reports the folder retained by the native chooser after toggling its only selected row.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabReportsToggledFinalRow(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        var root = Environment.GetEnvironmentVariable(ToggleRootVariable);
        if (application is null || root is null)
        {
            Skip.Test("Set RPF_FOLDER_LAB_APP and RPF_FOLDER_LAB_TOGGLE_ROOT for interactive native selection.");
            return;
        }

        var first = Path.Combine(root, FirstFolder);
        await Assert.That(Directory.Exists(first)).IsTrue();
        var contents = await RunFolderLabAsync(application, root, cancellationToken);
        await Assert.That(contents).Contains(LauncherWitness);
        await Assert.That(contents).Contains(AcceptedWitness);
        var marker = $"{ResultMarker}{Environment.NewLine}";
        await Assert.That(contents).Contains(marker);
        var selected = contents[(contents.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        await Assert.That(selected).IsEquivalentTo([first]);
    }

    /// <summary>Reports the current folder after clearing the name following a final-row toggle.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabReportsClearedFinalRow(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        var root = Environment.GetEnvironmentVariable(ClearedRootVariable);
        if (application is null || root is null)
        {
            Skip.Test("Set RPF_FOLDER_LAB_APP and RPF_FOLDER_LAB_CLEARED_ROOT for interactive native selection.");
            return;
        }

        await Assert.That(Directory.Exists(Path.Combine(root, FirstFolder))).IsTrue();
        var contents = await RunFolderLabAsync(application, root, cancellationToken);
        await Assert.That(contents).Contains(LauncherWitness);
        await Assert.That(contents).Contains(AcceptedWitness);
        var marker = $"{ResultMarker}{Environment.NewLine}";
        await Assert.That(contents).Contains(marker);
        var selected = contents[(contents.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        await Assert.That(selected).IsEquivalentTo([root]);
    }

    /// <summary>Checks the recent database written by the actual multiple-selection showcase.</summary>
    /// <param name="paths">The accepted folders.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRecentItems(params string[] paths)
    {
        var requested = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_RECENT");
        if (requested == "0")
        {
            await VerifyNoRecentItems(paths);
            return;
        }

        if (requested != "1")
        {
            return;
        }

        var directory = Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? throw new InvalidOperationException("An isolated data directory is required.");
        var file = Path.Combine(directory, "recently-used.xbel");
        await Assert.That(File.Exists(file)).IsTrue();
        await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var document = XDocument.Load(stream);
        var root = document.Root ?? throw new InvalidDataException("The recent-item database has no root.");
        XNamespace desktop = "http://www.freedesktop.org/standards/desktop-bookmarks";
        var commands = new List<string>();
        foreach (var path in paths)
        {
            var uri = new Uri(path).AbsoluteUri;
            var command = FindRecentCommand(root, desktop, uri);
            await Assert.That(command).IsNotNull();
            if (uri.Contains('%'))
            {
                await Assert.That(command!).Contains("/bin/sh");
            }

            commands.Add(command!);
        }

        if (paths.Length != 2 || !new Uri(paths[0]).AbsoluteUri.Contains('%') || !new Uri(paths[1]).AbsoluteUri.Contains('%'))
        {
            return;
        }

        await Assert.That(commands[0]).IsNotEqualTo(commands[1]);
    }

    /// <summary>Checks that disabling recent history did not add the accepted folders.</summary>
    /// <param name="paths">The accepted folders.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyNoRecentItems(string[] paths)
    {
        var directory = Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? throw new InvalidOperationException("An isolated data directory is required.");
        var file = Path.Combine(directory, "recently-used.xbel");
        if (!File.Exists(file))
        {
            return;
        }

        await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var root = XDocument.Load(stream).Root ?? throw new InvalidDataException("The recent-item database has no root.");
        foreach (var path in paths)
        {
            await Assert.That(HasRecentItem(root, new Uri(path).AbsoluteUri)).IsFalse();
        }
    }

    /// <summary>Checks whether the recent database contains an exact item URI.</summary>
    /// <param name="root">The recent database root.</param>
    /// <param name="uri">The item URI.</param>
    /// <returns>Whether the item is present.</returns>
    private static bool HasRecentItem(XElement root, string uri)
    {
        foreach (var item in root.Elements("bookmark"))
        {
            if ((string?)item.Attribute("href") == uri)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the first recorded application command for an exact recent-item URI.</summary>
    /// <param name="root">The recent database root.</param>
    /// <param name="desktop">The bookmark namespace.</param>
    /// <param name="uri">The item URI.</param>
    /// <returns>The stored command, or null when absent.</returns>
    private static string? FindRecentCommand(XElement root, XNamespace desktop, string uri)
    {
        foreach (var item in root.Elements("bookmark"))
        {
            if ((string?)item.Attribute("href") != uri)
            {
                continue;
            }

            using var applications = item.Descendants(desktop + "application").GetEnumerator();
            return applications.MoveNext() ? (string?)applications.Current.Attribute("exec") : null;
        }

        return null;
    }

    /// <summary>Runs the probe under a bounded child process and returns its report.</summary>
    /// <param name="application">The dashboard application path.</param>
    /// <param name="multiRoot">The optional multiple-selection directory.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <param name="deniedRoot">The optional inaccessible-folder fixture root.</param>
    /// <param name="vetoOnce">Whether the lab vetoes the first selection.</param>
    /// <param name="profileRoot">An optional private profile with a Contacts directory.</param>
    /// <param name="fixtures">The optional invalid-folder, accessibility, places, owner, link and shortcut settings.</param>
    /// <returns>The probe's report.</returns>
    private static async Task<string> RunFolderLabAsync(
        string application,
        string? multiRoot,
        CancellationToken cancellationToken,
        string? deniedRoot = null,
        bool vetoOnce = false,
        string? profileRoot = null,
        ((string Root, bool French)? Invalid, (string Root, bool French)? Accessible, string? CustomPlacesRoot,
            bool ImplicitOwner, bool? FollowLinks, string? XdgProfile, string? Shortcut) fixtures = default)
    {
        const int TimeoutSeconds = 90;
        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT") ?? Path.GetTempPath();
        _ = Directory.CreateDirectory(directory);
        var report = Path.Combine(directory, $"folder-lab-{Guid.NewGuid():N}.txt");
        using var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
        };
        ConfigureInvalidNativeHome(process.StartInfo, fixtures.XdgProfile, fixtures.Shortcut);
        process.StartInfo.ArgumentList.Add(Path.GetFullPath(application));
        process.StartInfo.Environment["RPF_FOLDER_LAB_REPORT"] = report;
        process.StartInfo.Environment["RPF_FOLDER_LAB_IMPLICIT_OWNER"] = fixtures.ImplicitOwner ? "1" : "0";
        process.StartInfo.Environment["RPF_FOLDER_LAB_NULL_PLACES"] = fixtures.Shortcut == "null-places" ? "1" : "0";
        ConfigureFollowLinks(process.StartInfo, fixtures.FollowLinks);
        ConfigureCustomPlacesProbe(process.StartInfo, fixtures.CustomPlacesRoot);

        ConfigureProbeEnvironment(process.StartInfo, profileRoot, vetoOnce);

        ConfigureXdgProbe(process.StartInfo, fixtures.XdgProfile, fixtures.Shortcut);

        ConfigureProfileProbe(process.StartInfo, profileRoot, fixtures.Shortcut == "profile");

        ConfigureInvalidProbe(process.StartInfo, fixtures.Invalid);
        ConfigureAccessibleProbe(process.StartInfo, fixtures.Accessible);

        ConfigureFolderRoots(process.StartInfo, deniedRoot, multiRoot);

        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }

        var diagnostics = await stdout + await stderr;
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, 0)).IsTrue().Because(diagnostics);
        await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
        return await File.ReadAllTextAsync(report, cancellationToken);
    }

    /// <summary>Configures exact custom shortcuts and GTK's known working-directory baseline.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="root">The private custom-places fixture root.</param>
    private static void ConfigureCustomPlacesProbe(ProcessStartInfo startInfo, string? root)
    {
        if (root is null)
        {
            _ = startInfo.Environment.Remove(CustomPlacesVariable);
            _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_SHORTCUT_CWD");
            return;
        }

        startInfo.Environment[CustomPlacesVariable] = root;
        _ = startInfo.Environment.Remove(AccessibilityClientVariable);
        var workingDirectory = Path.Combine(root, "Chooser working directory");
        _ = Directory.CreateDirectory(workingDirectory);
        startInfo.WorkingDirectory = workingDirectory;
        startInfo.Environment["RPF_FOLDER_LAB_SHORTCUT_CWD"] = workingDirectory;
    }

    /// <summary>Removes the raw-byte directory without decoding its name through .NET.</summary>
    /// <param name="root">The private test root.</param>
    /// <returns>The asynchronous cleanup task.</returns>
    private static async Task DeleteInvalidNativeHomeAsync(string root)
    {
        var startInfo = new ProcessStartInfo("/bin/bash") { UseShellExecute = false };
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add("rm -rf -- \"$1\"$'/bad\\xffprofile'");
        startInfo.ArgumentList.Add("rpf-invalid-home-cleanup");
        startInfo.ArgumentList.Add(root);
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start native home cleanup.");
        await process.WaitForExitAsync();
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, 0)).IsTrue();
    }

    /// <summary>Starts the probe with invalid bytes in a native path environment variable.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="root">The private test root.</param>
    /// <param name="shortcut">The optional shortcut scenario.</param>
    private static void ConfigureInvalidNativeHome(ProcessStartInfo startInfo, string? root, string? shortcut)
    {
        if (shortcut is not (InvalidProfileScenario or InvalidContactsScenario or InvalidMusicScenario or IndependentMusicScenario or
            InvalidMusicEnvironmentScenario or RelativeMusicEnvironmentScenario))
        {
            return;
        }

        startInfo.FileName = "/bin/bash";
        startInfo.ArgumentList.Add("-c");
        var script = shortcut switch
        {
            InvalidMusicEnvironmentScenario => "export XDG_MUSIC_DIR=\"$1\"$'/bad\\xffMusic'; shift; exec dotnet \"$@\"",
            RelativeMusicEnvironmentScenario => "export XDG_MUSIC_DIR=$'bad\\xffMusic'; shift; exec dotnet \"$@\"",
            _ => "raw_home=\"$1\"$'/bad\\xffprofile'; mkdir -p -- \"$raw_home\" || exit 1; export HOME=\"$raw_home\"; shift; exec dotnet \"$@\"",
        };
        startInfo.ArgumentList.Add(script);
        startInfo.ArgumentList.Add("rpf-invalid-home");
        startInfo.ArgumentList.Add(root ?? throw new InvalidOperationException("A private root is required."));
    }

    /// <summary>Configures the profile shortcut scenario.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="profile">The private profile, if requested.</param>
    /// <param name="enabled">Whether to test the profile shortcut.</param>
    private static void ConfigureProfileProbe(ProcessStartInfo startInfo, string? profile, bool enabled)
    {
        if (enabled)
        {
            _ = startInfo.Environment.Remove(ContactsVariable);
            startInfo.Environment["RPF_FOLDER_LAB_EXPECT_PROFILE"] = profile;
        }
        else
        {
            _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_EXPECT_PROFILE");
        }
    }

    /// <summary>Configures an isolated XDG directory for the showcase probe.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="profile">The private profile, if requested.</param>
    /// <param name="shortcut">The optional shortcut scenario.</param>
    private static void ConfigureXdgProbe(ProcessStartInfo startInfo, string? profile, string? shortcut)
    {
        startInfo.Environment["RPF_FOLDER_LAB_MIXED_PLACES"] = shortcut == MixedPlacesScenario ? "1" : "0";
        _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_EXPECT_DOWNLOADS");
        _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_EXPECT_DISABLED_DOWNLOADS");
        _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_EXPECT_DISABLED_VIDEOS");
        _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_EXPECT_INVALID_PROFILE");
        _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_EXPECT_INVALID_CONTACTS");
        _ = startInfo.Environment.Remove(InvalidMusicVariable);
        _ = startInfo.Environment.Remove(IndependentMusicVariable);
        if (profile is null)
        {
            _ = startInfo.Environment.Remove(VideosVariable);
            return;
        }

        startInfo.Environment["HOME"] = profile;
        startInfo.Environment["XDG_CONFIG_HOME"] = Path.Combine(profile, ConfigDirectory);
        if (ConfigureHomeDirectoryProbe(startInfo, profile, shortcut))
        {
            return;
        }

        if (shortcut == MixedPlacesScenario)
        {
            _ = startInfo.Environment.Remove(VideosVariable);
        }
        else if (shortcut == "videos-disabled")
        {
            _ = startInfo.Environment.Remove(VideosVariable);
            startInfo.Environment["RPF_FOLDER_LAB_EXPECT_DISABLED_VIDEOS"] = Path.Combine(profile, "Videos");
        }
        else if (shortcut is "downloads-disabled" or InvalidDownloadsScenario)
        {
            _ = startInfo.Environment.Remove(VideosVariable);
            startInfo.Environment["RPF_FOLDER_LAB_EXPECT_DISABLED_DOWNLOADS"] = shortcut == InvalidDownloadsScenario ? Path.Combine(profile, ReplacementName) : profile;
        }
        else if (shortcut == "downloads")
        {
            _ = startInfo.Environment.Remove(VideosVariable);
            startInfo.Environment["RPF_FOLDER_LAB_EXPECT_DOWNLOADS"] = Path.Combine(profile, "My Downloads");
        }
        else
        {
            startInfo.Environment[VideosVariable] = Path.Combine(profile, "My Videos");
        }
    }

    /// <summary>Configures valid-home Music environment overrides without a GLib setting.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="profile">The private test root.</param>
    /// <param name="shortcut">The requested shortcut scenario.</param>
    /// <returns>Whether this scenario was configured.</returns>
    private static bool ConfigureMusicEnvironmentProbe(ProcessStartInfo startInfo, string profile, string? shortcut)
    {
        if (shortcut is not (HomeMusicEnvironmentScenario or ValidMusicEnvironmentScenario))
        {
            return false;
        }

        _ = startInfo.Environment.Remove(VideosVariable);
        var disabled = shortcut == HomeMusicEnvironmentScenario;
        var expected = disabled ? profile : Path.Combine(profile, IndependentMusicDirectory);
        startInfo.Environment[disabled ? InvalidMusicVariable : IndependentMusicVariable] = expected;
        startInfo.Environment[MusicDirectoryVariable] = expected;
        return true;
    }

    /// <summary>Configures home-dependent known-folder scenarios.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="profile">The private test root.</param>
    /// <param name="shortcut">The requested shortcut scenario.</param>
    /// <returns>Whether this scenario was configured.</returns>
    private static bool ConfigureHomeDirectoryProbe(ProcessStartInfo startInfo, string profile, string? shortcut) =>
        ConfigureMusicEnvironmentProbe(startInfo, profile, shortcut) || ConfigureInvalidHomeProbe(startInfo, profile, shortcut);

    /// <summary>Configures the invalid native home collision fixture.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="profile">The private test root.</param>
    /// <param name="shortcut">The requested shortcut scenario.</param>
    /// <returns>Whether this scenario was configured.</returns>
    private static bool ConfigureInvalidHomeProbe(ProcessStartInfo startInfo, string profile, string? shortcut)
    {
        if (shortcut is not (InvalidProfileScenario or InvalidContactsScenario or InvalidMusicScenario or IndependentMusicScenario or
            InvalidMusicEnvironmentScenario or RelativeMusicEnvironmentScenario))
        {
            return false;
        }

        _ = startInfo.Environment.Remove(VideosVariable);
        _ = startInfo.Environment.Remove(MusicDirectoryVariable);
        var alias = Path.Combine(profile, ReplacementProfile);
        var (variable, expected) = shortcut switch
        {
            InvalidProfileScenario => ("RPF_FOLDER_LAB_EXPECT_INVALID_PROFILE", alias),
            InvalidContactsScenario => ("RPF_FOLDER_LAB_EXPECT_INVALID_CONTACTS", Path.Combine(alias, ContactsDirectory)),
            InvalidMusicScenario => (InvalidMusicVariable, Path.Combine(alias, MusicDirectory)),
            InvalidMusicEnvironmentScenario => (InvalidMusicVariable, Path.Combine(profile, ReplacementMusic)),
            RelativeMusicEnvironmentScenario => (IndependentMusicVariable, Path.Combine(profile, MusicDirectory)),
            _ => (IndependentMusicVariable, Path.Combine(profile, IndependentMusicDirectory)),
        };
        startInfo.Environment[variable] = expected;
        if (shortcut == IndependentMusicScenario)
        {
            startInfo.Environment[MusicDirectoryVariable] = expected;
        }

        startInfo.Environment["DOTNET_CLI_HOME"] = Path.Combine(profile, ConfigDirectory);
        return true;
    }

    /// <summary>Configures the optional symbolic-link scenario.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="followLinks">Whether the lab should follow links, or null to use its default.</param>
    private static void ConfigureFollowLinks(ProcessStartInfo startInfo, bool? followLinks)
    {
        if (followLinks is { } enabled)
        {
            startInfo.Environment["RPF_FOLDER_LAB_FOLLOW_LINKS"] = enabled ? "1" : "0";
        }
        else
        {
            _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_FOLLOW_LINKS");
        }
    }

    /// <summary>Configures the optional folder fixture roots.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="deniedRoot">The optional inaccessible-folder fixture root.</param>
    /// <param name="multiRoot">The optional multiple-selection directory.</param>
    private static void ConfigureFolderRoots(ProcessStartInfo startInfo, string? deniedRoot, string? multiRoot)
    {
        if (deniedRoot is null)
        {
            _ = startInfo.Environment.Remove(DeniedRootVariable);
        }
        else
        {
            startInfo.Environment[DeniedRootVariable] = deniedRoot;
        }

        if (multiRoot is not null)
        {
            startInfo.Environment[MultiRootVariable] = multiRoot;
        }
        else
        {
            _ = startInfo.Environment.Remove(MultiRootVariable);
        }
    }

    /// <summary>Configures the optional AT-SPI selection scenario.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="accessible">The optional fixture root and language.</param>
    private static void ConfigureAccessibleProbe(ProcessStartInfo startInfo, (string Root, bool French)? accessible)
    {
        if (accessible is not { } fixture)
        {
            _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_ATSPI_SELECT_ROOT");
            return;
        }

        startInfo.Environment["RPF_FOLDER_LAB_ATSPI_SELECT_ROOT"] = fixture.Root;
        startInfo.Environment["RPF_FOLDER_LAB_FRENCH"] = fixture.French ? "1" : "0";
    }

    /// <summary>Configures an optional localized invalid-folder fixture.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="invalid">The optional invalid-folder fixture root and language.</param>
    private static void ConfigureInvalidProbe(ProcessStartInfo startInfo, (string Root, bool French)? invalid)
    {
        if (invalid is not { } fixture)
        {
            _ = startInfo.Environment.Remove(InvalidRootVariable);
            return;
        }

        startInfo.Environment[InvalidRootVariable] = fixture.Root;
        startInfo.Environment["RPF_FOLDER_LAB_FRENCH"] = fixture.French ? "1" : "0";
    }

    /// <summary>Configures the optional profile and one-time veto scenarios.</summary>
    /// <param name="startInfo">The application process configuration.</param>
    /// <param name="profileRoot">The private profile, if requested.</param>
    /// <param name="vetoOnce">Whether the first attempt is vetoed.</param>
    private static void ConfigureProbeEnvironment(ProcessStartInfo startInfo, string? profileRoot, bool vetoOnce)
    {
        if (profileRoot is null)
        {
            _ = startInfo.Environment.Remove(ContactsVariable);
        }
        else
        {
            startInfo.Environment["HOME"] = profileRoot;
            startInfo.Environment[ContactsVariable] = Path.Combine(profileRoot, ContactsDirectory);
        }

        if (vetoOnce)
        {
            startInfo.Environment["RPF_FOLDER_LAB_VETO_ONCE"] = "1";
        }
        else
        {
            _ = startInfo.Environment.Remove("RPF_FOLDER_LAB_VETO_ONCE");
        }
    }
}
