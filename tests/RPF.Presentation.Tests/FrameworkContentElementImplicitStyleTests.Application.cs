// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Separates application-domain and dispatcher state from unrelated style tests.</summary>
public sealed partial class FrameworkContentElementImplicitStyleTests
{
    /// <summary>Runs an application scenario on a fresh owner and restores the previous singleton.</summary>
    /// <typeparam name="T">The immutable observations.</typeparam>
    /// <param name="action">The real application scenario.</param>
    /// <returns>The observations after the owner finishes.</returns>
    private static async Task<T> OnApplicationOwner<T>(Func<T> action)
    {
        const int TimeoutSeconds = 10;
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        current.SetValue(null, null);
        var owner = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        T? result = default;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception error)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }

        if (owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            current.SetValue(null, previous);
        }
        else
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The application style owner did not finish its scenario."));
        }

        failure?.Throw();
        return result!;
    }
}
