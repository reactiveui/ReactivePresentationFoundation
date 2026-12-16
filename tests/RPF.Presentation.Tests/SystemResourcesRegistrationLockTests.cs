// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>
/// A theme assembly registers its dictionaries from a static constructor, which can run while another thread holds the lock of the theme
/// dictionaries and waits for that constructor. A registration must therefore finish without that lock.
/// </summary>
[NotInParallel]
public sealed class SystemResourcesRegistrationLockTests
{
    /// <summary>The time that a registration may take while the lock is held elsewhere.</summary>
    private const int RegistrationSeconds = 10;

    /// <summary>A registration completes while another thread holds the lock of the theme dictionaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationDoesNotWaitForTheLockOfTheDictionaries()
    {
        var type = typeof(FrameworkElement).Assembly.GetType("System.Windows.SystemResources", throwOnError: true)!;
        var themeLock = (Lock)type.GetField("ThemeDictionaryLock", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var register = type.GetMethod("RegisterThemeDictionary", BindingFlags.Static | BindingFlags.NonPublic)!;
        var name = typeof(SystemResourcesRegistrationLockTests).Assembly.GetName().Name!;
        var factory = (Func<ResourceDictionary>)(static () => []);
        using ManualResetEventSlim held = new();
        using ManualResetEventSlim release = new();
        Thread holder = new(() =>
        {
            using (themeLock.EnterScope())
            {
                held.Set();
                release.Wait();
            }
        });
        holder.Start();
        try
        {
            await Task.Run(() => held.Wait());
            var worker = Task.Run(() => register.Invoke(null, [name, "themes/registrationlocktest", factory]));
            var finished = true;
            try
            {
                _ = await worker.WaitAsync(TimeSpan.FromSeconds(RegistrationSeconds));
            }
            catch (TimeoutException)
            {
                finished = false;
            }

            await Assert.That(finished).IsTrue();
        }
        finally
        {
            release.Set();
            holder.Join();
        }
    }
}
