// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the backdrop and the dark title bar that the Windows host sets through the desktop window manager, against a fake window manager.</summary>
public sealed class WindowsBackdropTests
{
    /// <summary>A build of Windows 10.</summary>
    private const int Windows10 = 19_045;

    /// <summary>A build of Windows 11 21H2.</summary>
    private const int Windows11 = 22_000;

    /// <summary>A build of Windows 11 22H2.</summary>
    private const int Windows11Update = 22_621;

    /// <summary>The window handle of the checks.</summary>
    private const nint Window = 0x1234;

    /// <summary>The <c>HRESULT</c> of a failure.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The support for each backdrop follows the build of the operating system as WPF checks it.</summary>
    /// <param name="build">The build.</param>
    /// <param name="kind">The backdrop.</param>
    /// <param name="expected">Whether the backdrop is supported.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Windows10, WindowBackdropKind.Auto, false)]
    [Arguments(Windows10, WindowBackdropKind.TabbedWindow, false)]
    [Arguments(Windows10, WindowBackdropKind.MainWindow, false)]
    [Arguments(Windows10, WindowBackdropKind.TransientWindow, true)]
    [Arguments(Windows10, WindowBackdropKind.None, true)]
    [Arguments(Windows11, WindowBackdropKind.Auto, false)]
    [Arguments(Windows11, WindowBackdropKind.MainWindow, true)]
    [Arguments(Windows11, WindowBackdropKind.TabbedWindow, false)]
    [Arguments(Windows11Update, WindowBackdropKind.Auto, true)]
    [Arguments(Windows11Update, WindowBackdropKind.TabbedWindow, true)]
    [Arguments(Windows11Update, WindowBackdropKind.TransientWindow, true)]
    public async Task SupportFollowsTheBuild(int build, WindowBackdropKind kind, bool expected)
    {
        var backdrop = new WindowsBackdrop(new FakeDwmApi(build));

        await Assert.That(backdrop.IsSupported(kind)).IsEqualTo(expected);
    }

    /// <summary>Each backdrop sets the system backdrop type WPF sets for it and extends the glass over the whole window first.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <param name="expected">The <c>DWM_SYSTEMBACKDROP_TYPE</c>.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowBackdropKind.Auto, WindowsBackdrop.BackdropTabbedWindow)]
    [Arguments(WindowBackdropKind.TabbedWindow, WindowsBackdrop.BackdropTabbedWindow)]
    [Arguments(WindowBackdropKind.MainWindow, WindowsBackdrop.BackdropMainWindow)]
    [Arguments(WindowBackdropKind.TransientWindow, WindowsBackdrop.BackdropTransientWindow)]
    public async Task BackdropSetsTheSystemBackdropType(WindowBackdropKind kind, int expected)
    {
        var api = new FakeDwmApi(Windows11Update);

        var set = new WindowsBackdrop(api).SetBackdrop(Window, kind);

        using (Assert.Multiple())
        {
            await Assert.That(set).IsTrue();
            await Assert.That(api.Frames.Count).IsEqualTo(1);
            await Assert.That(api.Frames[0]).IsEqualTo((Window, DwmMargins.SheetOfGlass));
            await Assert.That(api.Attributes.Count).IsEqualTo(1);
            await Assert.That(api.Attributes[0]).IsEqualTo((Window, WindowsBackdrop.SystemBackdropType, expected));
        }
    }

    /// <summary>No backdrop withdraws the glass and sets the none type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoBackdropWithdrawsTheGlass()
    {
        var api = new FakeDwmApi(Windows11Update);

        var set = new WindowsBackdrop(api).SetBackdrop(Window, WindowBackdropKind.None);

        using (Assert.Multiple())
        {
            await Assert.That(set).IsTrue();
            await Assert.That(api.Frames[0]).IsEqualTo((Window, default(DwmMargins)));
            await Assert.That(api.Attributes[0]).IsEqualTo((Window, WindowsBackdrop.SystemBackdropType, WindowsBackdrop.BackdropNone));
        }
    }

    /// <summary>Before Windows 11 22H2 the backdrop is not set at all, as WPF does not set it.</summary>
    /// <param name="build">The build.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Windows10)]
    [Arguments(Windows11)]
    public async Task OlderBuildsSetNothing(int build)
    {
        var api = new FakeDwmApi(build);

        var set = new WindowsBackdrop(api).SetBackdrop(Window, WindowBackdropKind.MainWindow);

        using (Assert.Multiple())
        {
            await Assert.That(set).IsFalse();
            await Assert.That(api.Frames.Count).IsEqualTo(0);
            await Assert.That(api.Attributes.Count).IsEqualTo(0);
        }
    }

    /// <summary>A failure of the window manager is reported to the caller, and a window handle of zero is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureAndNoWindowAreReported()
    {
        var failing = new FakeDwmApi(Windows11Update) { Result = Failure };
        var healthy = new FakeDwmApi(Windows11Update);

        using (Assert.Multiple())
        {
            await Assert.That(new WindowsBackdrop(failing).SetBackdrop(Window, WindowBackdropKind.MainWindow)).IsFalse();
            await Assert.That(new WindowsBackdrop(healthy).SetBackdrop(0, WindowBackdropKind.MainWindow)).IsFalse();
            await Assert.That(healthy.Attributes.Count).IsEqualTo(0);
        }
    }

    /// <summary>The dark title bar is the immersive dark mode attribute, from Windows 11 on.</summary>
    /// <param name="dark">Whether to use the dark mode.</param>
    /// <param name="expected">The value of the attribute.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, 1)]
    [Arguments(false, 0)]
    public async Task DarkModeSetsTheImmersiveAttribute(bool dark, int expected)
    {
        var api = new FakeDwmApi(Windows11);

        var set = new WindowsBackdrop(api).SetImmersiveDarkMode(Window, dark);

        using (Assert.Multiple())
        {
            await Assert.That(set).IsTrue();
            await Assert.That(api.Attributes[0]).IsEqualTo((Window, WindowsBackdrop.UseImmersiveDarkMode, expected));
        }
    }

    /// <summary>On Windows 10 the dark title bar is not set, and a failure is reported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DarkModeIsRefusedBeforeWindows11AndOnFailure()
    {
        var old = new FakeDwmApi(Windows10);
        var failing = new FakeDwmApi(Windows11) { Result = Failure };

        using (Assert.Multiple())
        {
            await Assert.That(new WindowsBackdrop(old).SetImmersiveDarkMode(Window, useDarkMode: true)).IsFalse();
            await Assert.That(old.Attributes.Count).IsEqualTo(0);
            await Assert.That(new WindowsBackdrop(failing).SetImmersiveDarkMode(Window, useDarkMode: true)).IsFalse();
        }
    }
}
