// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.Versioning;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Sends window messages to real RPF windows and compares the answers with the lines that genuine WPF 11 wrote.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed class WindowNativeTests
{
    /// <summary>The variable that tells the child process to run its scenario itself.</summary>
    private const string ChildVariable = "RPF_WINDOW_CHILD";

    /// <summary>The time that a child process may take.</summary>
    private const int ChildTimeoutSeconds = 120;

    /// <summary>What genuine WPF wrote for <see cref="WindowScenarios.RunStylus"/> on Windows 11 with .NET 10.0 Windows Desktop.</summary>
    private static readonly string[] ExpectedStylus =
    [
        "gesture default: 100",
        "gesture flicks off: 10100",
        "gesture press off: 10101",
        "gesture tap off: 10109",
        "gesture touch off: 10209",
        "gesture all on: 100",
    ];

    /// <summary>What genuine WPF wrote for <see cref="WindowScenarios.RunSession"/>.</summary>
    private static readonly string[] ExpectedSession =
    [
        "session shutdown: Shutdown",
        "session logoff: Logoff",
        "session cancelled: 0 Shutdown",
    ];

    /// <summary>What genuine WPF wrote for <see cref="PopupScenarios.Run"/>.</summary>
    private static readonly string[] ExpectedPopup =
    [
        "target: 208 231",
        "placement Bottom: 208,281 60x60",
        "placement Top: 208,171 60x60",
        "placement Right: 308,231 60x60",
        "placement Left: 148,231 60x60",
        "placement Center: 228,226 60x60",
        "placement Relative: 208,231 60x60",
        "placement Absolute: 0,0 60x60",
        "placement AbsolutePoint: 0,0 60x60",
        "placement RelativePoint: 208,231 60x60",
        "placement Mouse: 640,657 60x60",
        "placement MousePoint: 640,640 60x60",
        "mouse over window: 420,437 60x60",
        "offset: 221,294 60x60",
        "rectangle: 218,246 60x60",
        "custom: 248,231 60x60",
    ];

    /// <summary>What genuine WPF wrote for <see cref="ChromeScenarios.Run"/>.</summary>
    private static readonly string[] ExpectedChrome =
    [
        "outer: 400x400",
        "client: 400x400",
        "content: 400x400",
        "hit top left: 13",
        "hit top: 12",
        "hit top right: 14",
        "hit left: 10",
        "hit right: 11",
        "hit bottom left: 16",
        "hit bottom: 15",
        "hit bottom right: 17",
        "hit caption: 2",
        "hit client: 1",
        "hit outside: 1",
        "glass client: 400x400",
        "glass hit caption: 2",
        "no caption hit: 1",
        "hit test visible: True",
    ];

    /// <summary>What genuine WPF wrote for <see cref="MessageBoxScenarios.Run"/>.</summary>
    private static readonly string[] ExpectedMessageBox =
    [
        "OK/None/None: buttons=[2:OK] default=2 text=Scenario text result=OK",
        "OK/Asterisk/OK: buttons=[2:OK] default=2 text=Scenario text result=OK",
        "OKCancel/Exclamation/None: buttons=[1:OK|2:Cancel] default=1 text=Scenario text result=Cancel",
        "OKCancel/Question/Cancel: buttons=[1:OK|2:Cancel] default=2 text=Scenario text result=OK",
        "OKCancel/None/None: buttons=[1:OK|2:Cancel] default=1 text=Scenario text result=Cancel",
        "YesNo/Hand/No: buttons=[6:&Yes|7:&No] default=7 text=Scenario text result=Yes",
        "YesNo/None/None: buttons=[6:&Yes|7:&No] default=6 text=Scenario text result=No",
        "YesNoCancel/Question/None: buttons=[2:Cancel|6:&Yes|7:&No] default=6 text=Scenario text result=No",
        "YesNoCancel/None/Cancel: buttons=[2:Cancel|6:&Yes|7:&No] default=2 text=Scenario text result=Yes",
        "YesNoCancel/Asterisk/None: buttons=[2:Cancel|6:&Yes|7:&No] default=6 text=Scenario text result=Cancel",
        "owned: buttons=[2:OK] default=2 text=Scenario text owned=True result=OK",
    ];

    /// <summary>What genuine WPF wrote for <see cref="PrintScenarios.Run"/>.</summary>
    private static readonly string[] ExpectedPrint =
    [
        "before: queue=False ticket=False range=AllPages min=1 max=5",
        "press 2: dialog button=True result=False queue=True ticket=True range=AllPages",
        "press 1: dialog button=True result=True queue=True ticket=True range=AllPages",
    ];

    /// <summary>What genuine WPF wrote for <see cref="ClipboardScenarios.Run"/>.</summary>
    private static readonly string[] ExpectedClipboard =
    [
        "copy formats: CF13,Rich Text Format,Xaml",
        "copy all: DataObject,CF1,System.String,CF13,Rich Text Format,Xaml,Ole Private Data,CF16,CF7",
        "copy text: Hello world<cr><lf>",
        "empty copy formats: ",
        "cut formats: CF13,Rich Text Format,Xaml",
        "cut all: DataObject,CF1,System.String,CF13,Rich Text Format,Xaml,Ole Private Data,CF16,CF7",
        "cut text: Hello world<cr><lf>",
        "after cut: blocks=0 text=",
        "right after cut: blocks=0 text=",
        "after delete: blocks=0 text=",
        "after backspace: blocks=0 text=",
        "after text set: blocks=0 text=",
        "after load: blocks=0 text=",
        "single delete: blocks=0 text=",
        "single set: blocks=0 text=",
        "single cut: blocks=0 text=",
        "two cut: blocks=0 text=",
        "copy then cut: blocks=0 text=",
        "clear then cut: blocks=0 text=",
        "full sequence: blocks=0 text=",
        "collapse then cut: blocks=0 text=",
        "fresh: blocks=1 text=<cr><lf>",
    ];

    /// <summary>The answer to the gesture query equals that of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StylusGestureStatusMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(WindowScenarios.RunStylus));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedStylus));
    }

    /// <summary>The end of the session reaches the application as in genuine WPF.</summary>
    /// <remarks>It runs in a child process because it creates the one application of a process, which stays when the test ends.</remarks>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SessionEndingMatchesGenuineWpf()
    {
        ProcessStartInfo start = new("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(typeof(WindowNativeTests).Assembly.Location);
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add("/*/*/WindowNativeTests/SessionEndingInChildProcess");
        start.Environment[ChildVariable] = "1";
        using var child = Process.Start(start)!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
            await child.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
            }
        }

        var output = await stdout + await stderr;
#if NET11_0_OR_GREATER
        var status = await child.WaitForExitStatusAsync(CancellationToken.None);
        await Assert.That(status.Signal).IsNull().Because(output);
        await Assert.That(status.ExitCode).IsEqualTo(0).Because(output);
#else
        await Assert.That(child.ExitCode).IsEqualTo(0).Because(output);
#endif
    }

    /// <summary>The scenario of <see cref="SessionEndingMatchesGenuineWpf"/>; run only by the child process of that test.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SessionEndingInChildProcess()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is null)
        {
            Skip.Test("Runs in the child process of the test that starts it.");
        }

        var lines = await Task.Run(static () => OnWindow(WindowScenarios.RunSession));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedSession));
    }

    /// <summary>The places of popups beside a real window equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PopupPlacementMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(PopupScenarios.Run));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedPopup));
    }

    /// <summary>The hit tests and the client area of a window with a chrome equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ChromeMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(ChromeScenarios.Run));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedChrome));
    }

    /// <summary>Checks dismissal when native capture moves from a transient popup to its owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupCaptureMatchesWpf()
    {
        var lines = await Task.Run(static () => OnWindow(PopupScenarios.Capture));
        await Assert.That(string.Join("\n", lines)).IsEqualTo("popup=True closed=True owner=True");
    }

    /// <summary>Checks the physical positions of dialog buttons and icons against Windows Desktop 11.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MessageBoxReadingDirectionsMatchWpf()
    {
        var lines = await Task.Run(static () => OnWindow(MessageBoxScenarios.ReadingDirections));
        await Assert.That(string.Join("\n", lines)).IsEqualTo("yesLeft=True iconLeft=True result=No\nyesLeft=False iconLeft=False result=No");
    }

    /// <summary>The buttons, default button, text and results of real message boxes equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MessageBoxMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(MessageBoxScenarios.Run));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedMessageBox));
    }

    /// <summary>The print dialog answers Print and Cancel as genuine WPF does.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PrintMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(PrintScenarios.Run));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedPrint));
    }

    /// <summary>The formats that a copy and a cut of a rich text box leave on the clipboard of Windows equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClipboardMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(ClipboardScenarios.Run));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedClipboard));
    }

    /// <summary>Runs a scenario on a thread of its own with the Win32 backend as the host.</summary>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The lines of the scenario.</returns>
    private static List<string> OnWindow(Func<List<string>> scenario)
    {
        List<string>? lines = null;
        Exception? failure = null;
        Thread thread = new(() =>
        {
            using var backend = new WindowsNativeWindowBackend();
            var previous = PresentationRuntime.HostFactory;
            var previousSources = HwndSourceRuntime.WindowFactory;
            var previousMeasurer = System.Windows.Media.TextServices.Measurer;
            try
            {
                System.Windows.Media.TextServices.Measurer ??= new RPF.Wpf.Skia.SkiaTextMeasurer();
                System.Windows.Clipboard.Backend = new PlatformClipboardBackend(backend);
                PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
                HwndSourceRuntime.WindowFactory = new PlatformHwndSourceWindowFactory(backend, backend);
                lines = scenario();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
                HwndSourceRuntime.WindowFactory = previousSources;
                System.Windows.Media.TextServices.Measurer = previousMeasurer;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return failure is null ? lines! : throw new InvalidOperationException("The scenario failed.", failure);
    }
}
