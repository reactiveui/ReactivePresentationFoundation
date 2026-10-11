// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies how the taskbar item maps to launcher entry properties and how the desktop file ID of the application is found.</summary>
public sealed class LauncherEntryMappingTests
{
    /// <summary>A progress value used by the checks.</summary>
    private const double Progress = 0.25;

    /// <summary>The object path of a menu used by the checks.</summary>
    private const string Menu = "/com/rpf/jumplist";

    /// <summary>The program path used by the checks.</summary>
    private const string Program = "/opt/app/program";

    /// <summary>The path of the desktop file that the desktop launched the application from.</summary>
    private const string LaunchedPath = "/usr/share/applications/launched.desktop";

    /// <summary>None hides the progress bar and clears the urgent hint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneHidesProgress()
    {
        LauncherEntryProperties expected = new(false, 0, false, null);
        await Assert.That(LauncherEntryProperties.From(TaskbarItemProgressState.None, Progress, null)).IsEqualTo(expected);
    }

    /// <summary>Normal and Paused show the value without asking for attention.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NormalAndPausedShowTheValue()
    {
        LauncherEntryProperties normal = new(true, Progress, false, null);
        LauncherEntryProperties paused = new(true, Progress, false, Menu);
        await Assert.That(LauncherEntryProperties.From(TaskbarItemProgressState.Normal, Progress, null)).IsEqualTo(normal);
        await Assert.That(LauncherEntryProperties.From(TaskbarItemProgressState.Paused, Progress, Menu)).IsEqualTo(paused);
    }

    /// <summary>Error shows the value and asks for attention.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorShowsTheValueAndIsUrgent()
    {
        LauncherEntryProperties expected = new(true, Progress, true, null);
        await Assert.That(LauncherEntryProperties.From(TaskbarItemProgressState.Error, Progress, null)).IsEqualTo(expected);
    }

    /// <summary>Indeterminate shows the bar with no value, because the launcher has no indeterminate state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndeterminateShowsABarWithNoValue()
    {
        LauncherEntryProperties expected = new(true, 0, false, null);
        await Assert.That(LauncherEntryProperties.From(TaskbarItemProgressState.Indeterminate, Progress, null)).IsEqualTo(expected);
    }

    /// <summary>The desktop file ID comes from the RPF option first, then from the file the desktop launched the application from, then from the name of the program.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesktopIdFollowsTheDocumentedOrder()
    {
        var all = new Dictionary<string, string> { [LauncherDesktopId.OptionVariable] = "chosen", [LauncherDesktopId.LaunchedVariable] = LaunchedPath };
        var launched = new Dictionary<string, string> { [LauncherDesktopId.LaunchedVariable] = LaunchedPath };
        var none = new Dictionary<string, string>();
        await Assert.That(LauncherDesktopId.Resolve(name => all.GetValueOrDefault(name), Program)).IsEqualTo("chosen.desktop");
        await Assert.That(LauncherDesktopId.Resolve(name => launched.GetValueOrDefault(name), Program)).IsEqualTo("launched.desktop");
        await Assert.That(LauncherDesktopId.Resolve(name => none.GetValueOrDefault(name), $"{Program}.dll")).IsEqualTo("program.desktop");
        await Assert.That(LauncherDesktopId.Resolve(name => none.GetValueOrDefault(name), null)).IsNull();
        await Assert.That(LauncherDesktopId.ToApplicationUri("program.desktop")).IsEqualTo("application://program.desktop");
    }

    /// <summary>Supported XDG desktops select their shell owner, while an unknown desktop cannot authorize menu events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesktopSelectsTheLauncherAuthority()
    {
        await Assert.That(LauncherEntryPublisher.ResolveLauncherService("ubuntu:GNOME")).IsEqualTo("org.gnome.Shell");
        await Assert.That(LauncherEntryPublisher.ResolveLauncherService("KDE")).IsEqualTo("org.kde.plasmashell");
        await Assert.That(LauncherEntryPublisher.ResolveLauncherService("Unity:Unity7")).IsEqualTo("com.canonical.Unity");
        await Assert.That(LauncherEntryPublisher.ResolveLauncherService("Other")).IsNull();
        await Assert.That(LauncherEntryPublisher.ResolveLauncherService(null)).IsNull();
    }
}
