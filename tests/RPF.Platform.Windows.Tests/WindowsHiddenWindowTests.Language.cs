// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises real Windows input language messages on an isolated thread.</summary>
public partial class WindowsHiddenWindowTests
{
    /// <summary>A native layout request changes the language and reports the ordered transition.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel]
    public async Task LanguageChangeReachesManager()
    {
        const int ExpectedEvents = 4;
        const int ReturnChanging = 2;
        const int ReturnChanged = 3;
        SkipOffWindows();
        var result = await RunOnDedicatedThread(ObserveLanguage);
        if (result is null)
        {
            Skip.Test("Windows needs two loaded layouts with different input languages.");
            return;
        }

        await Assert.That(result.Current).IsEqualTo(result.Requested);
        await Assert.That(result.Restored).IsEqualTo(result.Original);
        await Assert.That(result.Events.Count).IsEqualTo(ExpectedEvents);
        await Assert.That(result.Events[0]).IsEqualTo((nameof(InputLanguageManager.InputLanguageChanging), result.Previous, result.Requested));
        await Assert.That(result.Events[1]).IsEqualTo((nameof(InputLanguageManager.InputLanguageChanged), result.Previous, result.Requested));
        await Assert.That(result.Events[ReturnChanging]).IsEqualTo((nameof(InputLanguageManager.InputLanguageChanging), result.Requested, result.Previous));
        await Assert.That(result.Events[ReturnChanged]).IsEqualTo((nameof(InputLanguageManager.InputLanguageChanged), result.Requested, result.Previous));
    }

    /// <summary>Requests a layout on a hidden window without changing focus or loading a layout.</summary>
    /// <returns>The observed transition or null when no different language is loaded.</returns>
    private static LanguageObservation? ObserveLanguage()
    {
        const uint InputLanguageChangeRequest = 0x0050;
        const int Capacity = 64;
        const uint Size = 100;
        var original = UnsafeNativeMethods.GetKeyboardLayout(0);
        var previous = WindowsInputLanguages.FromLayout(original);
        Span<nint> layouts = stackalloc nint[Capacity];
        var count = Math.Min(Capacity, UnsafeNativeMethods.GetKeyboardLayoutList(Capacity, ref layouts[0]));
        for (var i = 0; i < count; i++)
        {
            var next = WindowsInputLanguages.FromLayout(layouts[i]);
            if (next.Equals(previous))
            {
                continue;
            }

            using var backend = new WindowsNativeWindowBackend();
            var window = backend.CreateHidden("Language request"u8, Size, Size);
            var manager = InputLanguageManager.Current;
            var source = new PlatformInputLanguageSource(backend);
            manager.RegisterInputLanguageSource(source);
            var events = new List<(string Phase, string From, string To)>();
            manager.InputLanguageChanging += (_, e) => Record(nameof(InputLanguageManager.InputLanguageChanging), e);
            manager.InputLanguageChanged += (_, e) => Record(nameof(InputLanguageManager.InputLanguageChanged), e);
            string current;
            try
            {
                var handle = backend.GetWindowHandle(window);
                _ = UnsafeNativeMethods.SendMessage(handle, InputLanguageChangeRequest, 0, layouts[i]);
                current = manager.CurrentInputLanguage.Name;
                _ = UnsafeNativeMethods.SendMessage(handle, InputLanguageChangeRequest, 0, layouts[i]);
                _ = UnsafeNativeMethods.SendMessage(handle, InputLanguageChangeRequest, 0, original);
            }
            finally
            {
                source.Uninitialize();
                _ = UnsafeNativeMethods.ActivateKeyboardLayout(original, 0);
                _ = backend.Close(window);
            }

            return new(original.ToInt64(), UnsafeNativeMethods.GetKeyboardLayout(0).ToInt64(), previous.Name, next.Name, current, events);

            void Record(string name, InputLanguageEventArgs args) =>
                events.Add((name, args.PreviousLanguage.Name, args.NewLanguage.Name));
        }

        return null;
    }

    /// <summary>The native layout handles, language names and event order.</summary>
    /// <param name="Original">The original keyboard layout.</param>
    /// <param name="Restored">The keyboard layout after cleanup.</param>
    /// <param name="Previous">The original culture.</param>
    /// <param name="Requested">The requested culture.</param>
    /// <param name="Current">The culture the manager reported.</param>
    /// <param name="Events">The ordered language notifications.</param>
    private sealed record LanguageObservation(long Original, long Restored, string Previous, string Requested, string Current, List<(string Phase, string From, string To)> Events);
}
