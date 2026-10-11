// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises the window procedure of a window source: the hook sees every message, first, and answers a handled one.</summary>
public partial class WindowsSourceHookTests
{
    /// <summary>The message WM_NCCREATE.</summary>
    private const uint NonClientCreate = 0x0081;

    /// <summary>The message WM_CREATE.</summary>
    private const uint Create = 0x0001;

    /// <summary>The message WM_DESTROY.</summary>
    private const uint Destroy = 0x0002;

    /// <summary>The message WM_NCDESTROY.</summary>
    private const uint NonClientDestroy = 0x0082;

    /// <summary>A private message.</summary>
    private const uint User = 0x0400 + 7;

    /// <summary>The result the hook gives a private message.</summary>
    private const int Answer = 4242;

    /// <summary>The creation parameters of an invisible overlapped window.</summary>
    private static readonly NativeHwndSourceCreation Hidden = new(0, 0, 0, 0, 0, 80, 40, "hook", 0, false, false);

    /// <summary>The hook sees the creation messages, a handled private message is answered with the hook result, and closing shows the destruction messages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookSeesCreationAnswersAndSeesDestruction()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Win32 backend runs only on Windows.");
            return;
        }

        using var backend = new WindowsNativeWindowBackend();
        var hook = new Recorder();
        var identity = backend.CreateSourceWindow(Hidden, hook);
        await Assert.That(identity).IsNotEqualTo(0UL);
        await Assert.That(hook.Messages).Contains(NonClientCreate);
        await Assert.That(hook.Messages).Contains(Create);
        await Assert.That(hook.Messages.IndexOf(NonClientCreate)).IsLessThan(hook.Messages.IndexOf(Create));
        var handle = backend.GetNativeHandle(identity);
        await Assert.That(handle).IsNotEqualTo(nint.Zero);
        await Assert.That(NativeMethods.SendMessage(handle, User, 0, 0)).IsEqualTo((nint)Answer);
        _ = backend.Close(identity);
        await Assert.That(hook.Messages).Contains(Destroy);
        await Assert.That(hook.Messages).Contains(NonClientDestroy);
    }

    /// <summary>A hook replaced after creation takes over the messages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacedHookTakesOver()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Win32 backend runs only on Windows.");
            return;
        }

        using var backend = new WindowsNativeWindowBackend();
        var first = new Recorder();
        var second = new Recorder();
        var identity = backend.CreateSourceWindow(Hidden, first);
        backend.SetMessageHook(identity, second);
        _ = NativeMethods.SendMessage(backend.GetNativeHandle(identity), User, 0, 0);
        _ = backend.Close(identity);
        await Assert.That(second.Messages).Contains(User);
        await Assert.That(first.Messages).DoesNotContain(User);
    }

    /// <summary>Native calls the test needs.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sends a message to a window of this thread and waits for the answer.</summary>
        /// <param name="window">The native handle.</param>
        /// <param name="message">The message.</param>
        /// <param name="wordParameter">The first parameter.</param>
        /// <param name="longParameter">The second parameter.</param>
        /// <returns>The result of the window procedure.</returns>
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SendMessage(nint window, uint message, nuint wordParameter, nint longParameter);
    }

    /// <summary>Records the messages and handles the private one.</summary>
    private sealed class Recorder : INativeWindowMessageHook
    {
        /// <summary>Gets the messages in the order they arrived.</summary>
        internal List<uint> Messages { get; } = [];

        /// <inheritdoc/>
        public bool TryHandle(nint window, uint message, nuint wordParameter, nint longParameter, out nint result)
        {
            Messages.Add(message);
            result = message == User ? Answer : 0;
            return message == User;
        }
    }
}
