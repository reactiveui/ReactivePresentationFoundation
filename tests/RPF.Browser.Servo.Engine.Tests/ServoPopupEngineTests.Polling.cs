// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Verifies empty popup polling preserves the native handle space.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The repeated idle polls in the handle regression.</summary>
    private const int EmptyPopupPollCount = 4096;

    /// <summary>Verifies idle polls do not create transient child handles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyPopupPollingDoesNotConsumeChildHandles()
    {
        var result = await ServoEngineThread.InvokeAsync(MeasureEmptyPopupHandles);
        await Assert.That(result.Empty).IsTrue();
        await Assert.That(result.Next).IsEqualTo(result.Parent + 1);
    }

    /// <summary>Opens raw owned views without unrelated script request tokens.</summary>
    /// <returns>The polling results and successive native handles.</returns>
    private static unsafe (bool Empty, ulong Parent, ulong Next) MeasureEmptyPopupHandles()
    {
        var path = Environment.GetEnvironmentVariable(EnginePathVariable) ?? throw new InvalidOperationException("The real engine path is required.");
        var bytes = System.Text.Encoding.UTF8.GetBytes(path);
        ulong parent = 0;
        ulong next = 0;
        try
        {
            fixed (byte* pointer = bytes)
            {
                CheckPopupNativeStatus(NativeMethods.Open(pointer, (nuint)bytes.Length, 1, 1, out parent));
            }

            CheckPopupNativeStatus(NativeMethods.PopupEnable(parent, 1));
            var empty = true;
            for (var index = 0; index < EmptyPopupPollCount; ++index)
            {
                var status = NativeMethods.PopupTake(parent, 1, 1, out var child);
                empty &= status == 0 && child == 0;
                if (child != 0)
                {
                    CheckPopupNativeStatus(NativeMethods.Close(child));
                }
            }

            fixed (byte* pointer = bytes)
            {
                CheckPopupNativeStatus(NativeMethods.Open(pointer, (nuint)bytes.Length, 1, 1, out next));
            }

            return (empty, parent, next);
        }
        finally
        {
            if (next != 0)
            {
                CheckPopupNativeStatus(NativeMethods.Close(next));
            }

            if (parent != 0)
            {
                CheckPopupNativeStatus(NativeMethods.Close(parent));
            }
        }
    }

    /// <summary>Stops a raw native scenario when the adapter rejects an operation.</summary>
    /// <param name="status">The adapter status.</param>
    private static void CheckPopupNativeStatus(int status)
    {
        if (status >= 0)
        {
            return;
        }

        throw new InvalidOperationException($"Native popup operation returned {status}.");
    }
}
