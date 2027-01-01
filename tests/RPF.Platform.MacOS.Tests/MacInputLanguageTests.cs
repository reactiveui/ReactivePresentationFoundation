// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks live Text Input Sources selection and distributed notifications.</summary>
[NotInParallel]
public sealed partial class MacInputLanguageTests
{
    /// <summary>The manager observes both a requested change and a native switch back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardSelectionRoundTrips()
    {
        if (Environment.GetEnvironmentVariable("RPF_ISOLATED_APPKIT_INPUT") != "1")
        {
            Skip.Test("Requires an isolated input source list on a disposable macOS runner.");
            return;
        }

        var result = await AppKitThread.RunAsync(Observe);
        const int BothDirections = 2;
        await Assert.That(result.Requested).IsNotEqualTo(result.Original);
        await Assert.That(result.Selected).IsEqualTo(result.Requested);
        await Assert.That(result.Restored).IsEqualTo(result.Original);
        await Assert.That(result.Changing.Count).IsEqualTo(BothDirections);
        await Assert.That(result.Changed.Count).IsEqualTo(BothDirections);
        await Assert.That(result.Changing[0]).IsEqualTo((result.Original, result.Requested));
        await Assert.That(result.Changed[0]).IsEqualTo(result.Changing[0]);
        await Assert.That(result.Changing[1]).IsEqualTo((result.Requested, result.Original));
        await Assert.That(result.Changed[1]).IsEqualTo(result.Changing[1]);
    }

    /// <summary>Retains the original source even when several keyboards share its culture.</summary>
    /// <returns>The selected languages and both pairs of notifications.</returns>
    private static Observation Observe()
    {
        var original = NativeMethods.CopyCurrent();
        if (original == 0)
        {
            throw new InvalidOperationException("No current macOS keyboard source.");
        }

        try
        {
            using var backend = new MacNativeWindowBackend();
            var previous = backend.GetCurrentInputLanguage();
            var next = FindAlternative(backend, previous);
            return next is null
                ? WithTemporaryKeyboard(backend, original, previous)
                : Switch(backend, original, previous, next);
        }
        finally
        {
            NativeMethods.Release(original);
        }
    }

    /// <summary>Finds a keyboard with a different culture.</summary>
    /// <param name="backend">The native backend.</param>
    /// <param name="previous">The initial culture.</param>
    /// <returns>An alternative, if enabled.</returns>
    private static CultureInfo? FindAlternative(MacNativeWindowBackend backend, CultureInfo previous)
    {
        var languages = backend.GetInputLanguages();
        for (var index = 0; index < languages.Count; index++)
        {
            if (!languages[index].Equals(previous))
            {
                return languages[index];
            }
        }

        return null;
    }

    /// <summary>Temporarily enables a second Apple keyboard on a single-language runner.</summary>
    /// <param name="backend">The native backend.</param>
    /// <param name="original">The retained original keyboard.</param>
    /// <param name="previous">The initial culture.</param>
    /// <returns>The keyboard observations.</returns>
    private static Observation WithTemporaryKeyboard(MacNativeWindowBackend backend, nint original, CultureInfo previous)
    {
        var id = previous.TwoLetterISOLanguageName == "fr" ? "com.apple.keylayout.German" : "com.apple.keylayout.French";
        using var value = new NSString(id);
        using var key = new NSString(MacTextInputSources.StringConstant("kTISPropertyInputSourceID")
            ?? throw new InvalidOperationException("Missing input source identifier key."));
        using var filter = NSDictionary.FromObjectAndKey(value, key);
        var sources = NativeMethods.CreateList(filter.Handle, true);
        try
        {
            if (sources == 0 || NativeMethods.Count(sources) != 1)
            {
                throw new InvalidOperationException("Cannot locate the alternate Apple keyboard.");
            }

            var keyboard = NativeMethods.First(sources, 0);
            if (IsEnabled(keyboard))
            {
                throw new InvalidOperationException("The alternate keyboard is already enabled but reports no distinct language.");
            }

            if (NativeMethods.Enable(keyboard) != 0)
            {
                throw new InvalidOperationException("Cannot enable the alternate Apple keyboard.");
            }

            try
            {
                PumpUntil(() => FindAlternative(backend, previous) is not null);
                return Switch(backend, original, previous, FindAlternative(backend, previous) ?? throw new InvalidOperationException("The alternate language disappeared."));
            }
            finally
            {
                CheckDisabled(NativeMethods.Disable(keyboard));
            }
        }
        finally
        {
            if (sources != 0)
            {
                NativeMethods.Release(sources);
            }
        }
    }

    /// <summary>Protects the runner's pre-existing keyboards from removal.</summary>
    /// <param name="keyboard">The installed keyboard returned by Text Input Sources.</param>
    /// <returns>Whether this exact source is enabled.</returns>
    private static bool IsEnabled(nint keyboard)
    {
        using var key = new NSString(MacTextInputSources.StringConstant("kTISPropertyInputSourceIsEnabled")
            ?? throw new InvalidOperationException("Missing keyboard enabled property key."));
        var value = NativeMethods.GetProperty(keyboard, key.Handle);
        return ObjCRuntime.Runtime.GetNSObject<NSNumber>(value)?.BoolValue
            ?? throw new InvalidOperationException("Cannot read the installed keyboard's enabled state.");
    }

    /// <summary>Reports cleanup failures.</summary>
    /// <param name="status">The TIS operation result.</param>
    private static void CheckDisabled(int status)
    {
        if (status != 0)
        {
            throw new InvalidOperationException("Could not disable the temporary keyboard.");
        }
    }

    /// <summary>Changes through the manager and restores through Text Input Sources.</summary>
    /// <param name="backend">The native backend.</param>
    /// <param name="original">The retained original keyboard.</param>
    /// <param name="previous">The initial culture.</param>
    /// <param name="next">The alternate culture.</param>
    /// <returns>The keyboard observations.</returns>
    private static Observation Switch(MacNativeWindowBackend backend, nint original, CultureInfo previous, CultureInfo next)
    {
        const int BothDirections = 2;
        var manager = InputLanguageManager.Current;
        var source = new PlatformInputLanguageSource(backend);
        manager.RegisterInputLanguageSource(source);
        List<(string From, string To)> changing = [];
        List<(string From, string To)> changed = [];
        manager.InputLanguageChanging += Changing;
        manager.InputLanguageChanged += Changed;
        try
        {
            string selected;
            try
            {
                manager.CurrentInputLanguage = next;
                PumpUntil(() => changed.Count > 0);
                selected = manager.CurrentInputLanguage.Name;
            }
            finally
            {
                Restore(original);
            }

            PumpUntil(() => changed.Count >= BothDirections);
            return new(previous.Name, next.Name, selected, manager.CurrentInputLanguage.Name, changing, changed);
        }
        finally
        {
            manager.InputLanguageChanging -= Changing;
            manager.InputLanguageChanged -= Changed;
            source.Uninitialize();
        }

        void Changing(object? _, InputLanguageEventArgs args) => changing.Add((args.PreviousLanguage.Name, args.NewLanguage.Name));
        void Changed(object? _, InputLanguageEventArgs args) => changed.Add((args.PreviousLanguage.Name, args.NewLanguage.Name));
    }

    /// <summary>Restores the exact input source retained before the test.</summary>
    /// <param name="original">The retained source.</param>
    private static void Restore(nint original)
    {
        if (NativeMethods.Select(original) != 0)
        {
            throw new InvalidOperationException("Could not restore the original keyboard.");
        }
    }

    /// <summary>Pumps the main thread until distributed notifications arrive.</summary>
    /// <param name="complete">The condition that completes this phase.</param>
    private static void PumpUntil(Func<bool> complete)
    {
        const int TimeoutSeconds = 10;
        const double PollSeconds = 0.02;
        var start = Stopwatch.GetTimestamp();
        while (!complete())
        {
            if (Stopwatch.GetElapsedTime(start).TotalSeconds >= TimeoutSeconds)
            {
                throw new TimeoutException("No macOS input source transition within the deadline.");
            }

            NSRunLoop.Main.RunUntil(NSDate.FromTimeIntervalSinceNow(PollSeconds));
        }
    }

    /// <summary>Native operations used only for fixture setup and restoration.</summary>
    private static partial class NativeMethods
    {
        /// <summary>The Text Input Sources library.</summary>
        private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";

        /// <summary>The Core Foundation library.</summary>
        private const string CoreFoundationLibrary = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        /// <summary>Retains the selected keyboard.</summary>
        /// <returns>The retained source.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISCopyCurrentKeyboardInputSource")]
        internal static partial nint CopyCurrent();

        /// <summary>Restores a keyboard.</summary>
        /// <param name="source">The keyboard to update.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISSelectInputSource")]
        internal static partial int Select(nint source);

        /// <summary>Finds installed keyboards.</summary>
        /// <param name="properties">The input source filter.</param>
        /// <param name="includeAll">Whether to include disabled sources.</param>
        /// <returns>The retained array of matching sources.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISCreateInputSourceList")]
        internal static partial nint CreateList(nint properties, [MarshalAs(UnmanagedType.U1)] bool includeAll);

        /// <summary>Reads a property from the installed input source.</summary>
        /// <param name="source">The selected candidate.</param>
        /// <param name="key">The Text Input Sources property key.</param>
        /// <returns>The borrowed property value.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISGetInputSourceProperty")]
        internal static partial nint GetProperty(nint source, nint key);

        /// <summary>Enables the temporary keyboard.</summary>
        /// <param name="source">The keyboard to update.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISEnableInputSource")]
        internal static partial int Enable(nint source);

        /// <summary>Disables the temporary keyboard.</summary>
        /// <param name="source">The keyboard to update.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISDisableInputSource")]
        internal static partial int Disable(nint source);

        /// <summary>Counts matching keyboards.</summary>
        /// <param name="array">The array of matching sources.</param>
        /// <returns>The number of sources.</returns>
        [LibraryImport(CoreFoundationLibrary, EntryPoint = "CFArrayGetCount")]
        internal static partial nint Count(nint array);

        /// <summary>Reads a keyboard from the list.</summary>
        /// <param name="array">The array of matching sources.</param>
        /// <param name="index">The source position.</param>
        /// <returns>The borrowed keyboard reference.</returns>
        [LibraryImport(CoreFoundationLibrary, EntryPoint = "CFArrayGetValueAtIndex")]
        internal static partial nint First(nint array, nint index);

        /// <summary>Releases a retained object.</summary>
        /// <param name="value">The retained object.</param>
        [LibraryImport(CoreFoundationLibrary, EntryPoint = "CFRelease")]
        internal static partial void Release(nint value);
    }

    /// <summary>The observed selection and event payloads.</summary>
    /// <param name="Original">The original culture.</param>
    /// <param name="Requested">The requested culture.</param>
    /// <param name="Selected">The selected culture.</param>
    /// <param name="Restored">The restored culture.</param>
    /// <param name="Changing">The changing notifications.</param>
    /// <param name="Changed">The changed notifications.</param>
    private sealed record Observation(string Original, string Requested, string Selected, string Restored, List<(string From, string To)> Changing, List<(string From, string To)> Changed);
}
