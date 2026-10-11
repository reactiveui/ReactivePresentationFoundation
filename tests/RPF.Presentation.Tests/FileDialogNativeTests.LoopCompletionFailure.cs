// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that nested callback failure prevents consumption of a ready completion.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyLoopCompletionFailure(string root)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "loop-completion-failure")).FullName;
        var driver = new LoopCompletionFailureDriver();
        var observed = RunOnGtkWorker(() =>
        {
            using (driver)
            {
                using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
                return driver.Execute(backend);
            }
        });

        var retry = Drive(
            () => new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false }.ShowDialog(),
            static (window, _, _) => NativeMethods.Respond(window, Cancel));
        await Assert.That(driver.Ready).IsTrue();
        await Assert.That(driver.FirstDispatched).IsTrue();
        await Assert.That(driver.InsideCompletion).IsTrue();
        await Assert.That(ReferenceEquals(observed, driver.Expected)).IsTrue();
        await Assert.That(driver.CompletionsAfterReady).IsEqualTo(0);
        await Assert.That(retry).IsFalse();
    }

    /// <summary>Arms a completion and injects a failure in its nested native iteration.</summary>
    private sealed class LoopCompletionFailureDriver : IDisposable
    {
        /// <summary>The rooted first idle callback.</summary>
        private readonly QueuedCancelCallback _first;

        /// <summary>The rooted nested idle callback.</summary>
        private readonly QueuedCancelCallback _second;

        /// <summary>The pending first source.</summary>
        private uint _firstSource;

        /// <summary>The pending nested source.</summary>
        private uint _secondSource;

        /// <summary>Whether the nested callback reported its failure.</summary>
        private bool _failed;

        /// <summary>Initializes a new instance of the <see cref="LoopCompletionFailureDriver"/> class.</summary>
        public LoopCompletionFailureDriver()
        {
            _first = First;
            _second = Second;
        }

        /// <summary>Gets the expected callback failure.</summary>
        public Exception Expected { get; } = new IOException("nested loop callback failure");

        /// <summary>Gets whether completion was armed.</summary>
        public bool Ready { get; private set; }

        /// <summary>Gets whether the first idle source ran.</summary>
        public bool FirstDispatched { get; private set; }

        /// <summary>Gets whether the second source ran inside completion.</summary>
        public bool InsideCompletion { get; private set; }

        /// <summary>Gets the number of completion checks after arming.</summary>
        public int CompletionsAfterReady { get; private set; }

        /// <summary>Runs the actual loop and returns its original callback failure.</summary>
        /// <param name="backend">The real GTK backend.</param>
        /// <returns>The captured failure, if any.</returns>
        public Exception? Execute(IDisposable backend)
        {
            var window = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var loop = Backend.Assembly.GetType("Microsoft.Win32.GtkDialogLoop", throwOnError: true)!;
            var run = loop.GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic)!;
            Action check = Check;
            Func<int?> completed = Completed;
            try
            {
                _ = Drive(() => (int)run.Invoke(null, [window, check, null, null, null, completed, null])!, Tick);
                return null;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                return exception.InnerException;
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_firstSource != 0)
            {
                _ = NativeMethods.RemoveQueuedCancel(_firstSource);
            }

            if (_secondSource != 0)
            {
                _ = NativeMethods.RemoveQueuedCancel(_secondSource);
            }

            GC.KeepAlive(_first);
            GC.KeepAlive(_second);
        }

        /// <summary>Arms the first idle source when the chooser is visible.</summary>
        /// <param name="window">The visible window.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The automation tick.</param>
        private void Tick(nint window, bool message, int tick)
        {
            _ = tick;
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (Ready)
            {
                return;
            }

            _firstSource = NativeMethods.AddQueuedCancel(DefaultSourcePriority, Marshal.GetFunctionPointerForDelegate(_first), window, 0);
            Ready = true;
        }

        /// <summary>Queues the nested idle source.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Zero to remove this source.</returns>
        private int First(nint window)
        {
            _firstSource = 0;
            FirstDispatched = true;
            _secondSource = NativeMethods.AddQueuedCancel(DefaultSourcePriority, Marshal.GetFunctionPointerForDelegate(_second), window, 0);
            return 0;
        }

        /// <summary>Records the nested callback failure.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Zero to remove this source.</returns>
        private int Second(nint window)
        {
            _ = window;
            _secondSource = 0;
            InsideCompletion = HasCompletionSourceOnStack();
            _failed = true;
            return 0;
        }

        /// <summary>Throws the captured callback failure on the owner thread.</summary>
        private void Check()
        {
            if (!_failed)
            {
                return;
            }

            throw Expected;
        }

        /// <summary>Consumes the ready response if the loop allows it.</summary>
        /// <returns>The accepted response when armed.</returns>
        private int? Completed()
        {
            if (!Ready)
            {
                return null;
            }

            CompletionsAfterReady++;
            return Accept;
        }
    }
}
