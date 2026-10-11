// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs the composition target of a window source on Windows and compares the result with the lines that genuine WPF 11 wrote.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed class HostingNativeTests
{
    /// <summary>What genuine WPF wrote for <see cref="HostingScenarios.RunTarget"/> on Windows 11 with .NET 10.0 Windows Desktop.</summary>
    private static readonly string[] ExpectedTarget =
    [
        "target same: True",
        "target defaults: Default #FF000000 perpixel=False root=True",
        "target device: [1,1,0,0] [1,1,0,0]",
        "target set: SoftwareOnly #FFFF0000 root=True",
        "target cleared: True",
        "target bad mode: InvalidEnumArgumentException",
        "target zero handle: ArgumentException",
        "target dpi event: 96 192 240 handled=False",
        "target after dpi message: [2,2,0,0] [0.5,0.5,0,0]",
        "target dpi default: 96",
        "target disposed mode: no exception",
        "target disposed root: ObjectDisposedException",
        "target disposed transform: ObjectDisposedException",
        "target dispose twice: ok",
    ];

    /// <summary>What genuine WPF wrote for <see cref="D3DScenarios.Run"/> on Windows 11 with .NET 10.0 Windows Desktop and a Direct3D 9Ex device.</summary>
    private static readonly string[] ExpectedImage =
    [
        "new: 0x0 size=0x0 front=True frozen=False metadata=True",
        "dpi: 0x0 size=0x0 front=True frozen=False metadata=True",
        "unlock unlocked: InvalidOperationException",
        "dirty unlocked: InvalidOperationException",
        "buffer unlocked: InvalidOperationException",
        "bad type: InvalidOperationException",
        "unlock twice: InvalidOperationException",
        "trylock: True",
        "dirty without buffer: InvalidOperationException",
        "dirty negative: InvalidOperationException",
        "cleared: 0x0 size=0x0 front=True frozen=False metadata=True",
        "device: True",
        "surface a8r8g8b8: 64x32 size=64x32 front=True frozen=False metadata=True",
        "surface x8r8g8b8: 64x32 size=64x32 front=True frozen=False metadata=True",
        "surface r5g6b5: NotSupportedException",
        "dirty outside: ArgumentOutOfRangeException",
        "dirty empty: no exception",
        "dirty negative size: ArgumentOutOfRangeException",
        "dirty: 64x32 size=64x32 front=True frozen=False metadata=True",
        "clone: 64x32 size=64x32 front=True frozen=False metadata=True",
        "freeze: InvalidOperationException",
        "front changes: 0",
        "released: 0x0 size=0x0 front=True frozen=False metadata=True",
    ];

    /// <summary>The lines of RPF equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TargetMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(HostingScenarios.RunTarget));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedTarget));
    }

    /// <summary>The lines of RPF for a back buffer of a real Direct3D 9 device equal those of genuine WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ImageMatchesGenuineWpf()
    {
        var lines = await Task.Run(static () => OnWindow(D3DScenarios.Run));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(string.Join("\n", ExpectedImage));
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
            try
            {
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
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return failure is null ? lines! : throw new InvalidOperationException("The scenario failed.", failure);
    }
}
