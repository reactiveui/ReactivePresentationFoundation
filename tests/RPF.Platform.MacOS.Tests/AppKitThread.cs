// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using AppKit;
using Foundation;
using Microsoft.Testing.Platform.Builder;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Keeps AppKit on the process main thread while the test runner schedules its own workers.</summary>
internal static class AppKitThread
{
    /// <summary>Serializes native observations on the owner thread.</summary>
    private static readonly BlockingCollection<Action> Operations = new();

    /// <summary>Initializes the native application and processes operations until TUnit completes.</summary>
    /// <param name="args">The testing platform arguments.</param>
    /// <returns>The testing platform exit code.</returns>
    internal static Task<int> Run(string[] args)
    {
        NSApplication.Init();
        var app = NSApplication.SharedApplication;
        app.ActivationPolicy = NSApplicationActivationPolicy.Regular;
        app.FinishLaunching();
        var tests = Task.Run(async () =>
        {
            try
            {
                var builder = await TestApplication.CreateBuilderAsync(args);
                builder.AddSelfRegisteredExtensions(args);
                using var application = await builder.BuildAsync();
                return await application.RunAsync();
            }
            finally
            {
                Operations.CompleteAdding();
            }
        });
        const int PollMilliseconds = 20;
        while (!tests.IsCompleted)
        {
            using var pool = new NSAutoreleasePool();
            if (Operations.TryTake(out var operation, PollMilliseconds))
            {
                operation();
            }

            NSRunLoop.Main.RunUntil(NSDate.Now);
        }

        return tests;
    }

    /// <summary>Performs all reads and disposal of thread-affine objects before returning their values.</summary>
    /// <typeparam name="T">The captured result.</typeparam>
    /// <param name="observe">The main thread operation.</param>
    /// <returns>The observed values or the exception from the owner thread.</returns>
    internal static Task<T> RunAsync<T>(Func<T> observe)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Operations.Add(() =>
        {
            try
            {
                completion.SetResult(observe());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        return completion.Task;
    }
}
