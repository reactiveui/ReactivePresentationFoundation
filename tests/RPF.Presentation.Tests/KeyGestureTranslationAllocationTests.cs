// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Guards the allocation of translating a key press through the gestures of bound commands, and the order of the match.</summary>
[NotInParallel]
public sealed class KeyGestureTranslationAllocationTests
{
    /// <summary>The number of bound commands whose gestures do not match the key.</summary>
    private const int Commands = 40;

    /// <summary>The number of function keys the gestures of the bound commands cycle through.</summary>
    private const int FunctionKeys = 12;

    /// <summary>The number of key presses that warm the paths up.</summary>
    private const int WarmUp = 50;

    /// <summary>The number of measured key presses.</summary>
    private const int Presses = 500;

    /// <summary>
    /// The largest allocation per key press, in bytes. Copying the bindings of the element and the gestures of every bound command allocated
    /// about 2,600 bytes per press with 40 commands before the gestures were matched in place.
    /// </summary>
    private const double BytesPerPressBound = 64;

    /// <summary>The longest wait for a scenario on its own dispatcher thread.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>A key that matches no gesture of the bound commands does not copy the bindings or the gestures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnUnmatchedKeyDoesNotCopyTheBindingsOrTheirGestures()
    {
        var (executed, bytes) = await RunOnDispatcherThread(static () =>
        {
            var element = new Border();
            var executed = 0;
            for (var index = 0; index < Commands; index++)
            {
                var command = new RoutedCommand();
                _ = command.InputGestures.Add(new KeyGesture(Key.F1 + (index % FunctionKeys), ModifierKeys.Control));
                _ = element.CommandBindings.Add(new(command, (_, _) => executed++, static (_, e) => e.CanExecute = true));
            }

            var press = new KeyEventArgs(Key.A) { RoutedEvent = Keyboard.KeyDownEvent };
            for (var index = 0; index < WarmUp; index++)
            {
                element.RaiseEvent(press);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < Presses; index++)
            {
                element.RaiseEvent(press);
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            return (executed, bytes / (double)Presses);
        });

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Unmatched key: {bytes:F1} bytes per press");
        await Assert.That(executed).IsEqualTo(0);
        await Assert.That(bytes).IsLessThanOrEqualTo(BytesPerPressBound);
    }

    /// <summary>A gesture of an instance binding wins over the same gesture of a class binding, and a class gesture still runs its command.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InstanceGesturesMatchBeforeClassGestures()
    {
        var calls = await RunOnDispatcherThread(static () =>
        {
            var calls = new List<string>();
            var element = new GestureElement();
            var instance = new RoutedCommand();
            _ = instance.InputGestures.Add(new KeyGesture(Key.F5));
            _ = element.CommandBindings.Add(new(instance, (_, _) => calls.Add("instance"), static (_, e) => e.CanExecute = true));
            GestureElement.Calls = calls;
            var press = new KeyEventArgs(Key.F5) { RoutedEvent = Keyboard.KeyDownEvent };
            element.RaiseEvent(press);
            calls.Add(press.Handled ? "handled" : "unhandled");
            element.CommandBindings.Clear();
            press = new(Key.F5) { RoutedEvent = Keyboard.KeyDownEvent };
            element.RaiseEvent(press);
            calls.Add(press.Handled ? "handled" : "unhandled");
            GestureElement.Calls = null;
            return calls;
        });

        await Assert.That(string.Join(',', calls)).IsEqualTo("instance,handled,class,handled");
    }

    /// <summary>Runs a scenario on a new thread with its own dispatcher.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The scenario result.</returns>
    private static Task<T> RunOnDispatcherThread<T>(Func<T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(scenario());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task.WaitAsync(Timeout);
    }

    /// <summary>An element whose class binds a command with the F5 gesture.</summary>
    private sealed class GestureElement : Border
    {
        /// <summary>Initializes static members of the <see cref="GestureElement"/> class.</summary>
        static GestureElement()
        {
            _ = Probe.InputGestures.Add(new KeyGesture(Key.F5));
            CommandManager.RegisterClassCommandBinding(typeof(GestureElement), new(Probe, static (_, _) => Calls?.Add("class"), static (_, e) => e.CanExecute = true));
        }

        /// <summary>Gets the command the class binds.</summary>
        public static RoutedCommand Probe { get; } = new();

        /// <summary>Gets or sets the list that records the class handler calls.</summary>
        public static List<string>? Calls { get; set; }
    }
}
