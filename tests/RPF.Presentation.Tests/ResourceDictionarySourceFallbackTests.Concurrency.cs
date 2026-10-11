// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that synchronous recursion detection does not reserve resources in independent tasks.</summary>
public sealed partial class ResourceDictionarySourceFallbackTests
{
    /// <summary>A constructor-scheduled independent load may visit the same URI while its parent is active or after completion.</summary>
    /// <param name="parentStillActive">Whether the original constructor remains blocked during the independent visit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorScheduledLoadDoesNotInheritSourceVisits(bool parentStillActive)
    {
        const int timeoutSeconds = 10;
        TimeSpan timeout = TimeSpan.FromSeconds(timeoutSeconds);
        using var fixture = new Fixture();
        string assemblyName = typeof(DictionarySourceConstructorCallback).Assembly.GetName().Name!;
        Uri source = fixture.Write(
            "independent.xaml",
            $"<ResourceDictionary xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " +
            $"xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly={assemblyName}'>" +
            $"<local:{nameof(DictionarySourceConstructorCallback)} x:Key='{ValueKey}'/></ResourceDictionary>");
        var constructorEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var childMayRun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var parentMayFinish = new ManualResetEventSlim();
        Task<ResourceDictionary>? child = null;
        DictionarySourceConstructorCallback.OnConstructed.Value = () =>
        {
            DictionarySourceConstructorCallback.OnConstructed.Value = null;
            child = Task.Run(async () =>
            {
                await childMayRun.Task;
                return new ResourceDictionary { Source = source };
            });
            constructorEntered.SetResult();
            if (parentMayFinish.Wait(timeout))
            {
                return;
            }

            throw new TimeoutException("The source constructor was not released.");
        };
        Task<ResourceDictionary> parent = Task.Run(() => new ResourceDictionary { Source = source });
        DictionarySourceConstructorCallback.OnConstructed.Value = null;
        try
        {
            await constructorEntered.Task.WaitAsync(timeout);
            if (!parentStillActive)
            {
                parentMayFinish.Set();
                _ = await parent.WaitAsync(timeout);
            }

            childMayRun.SetResult();
            ResourceDictionary loaded = await child!.WaitAsync(timeout);
            await Assert.That(loaded[ValueKey]).IsTypeOf<DictionarySourceConstructorCallback>();
        }
        finally
        {
            parentMayFinish.Set();
            _ = childMayRun.TrySetResult();
            _ = await parent.WaitAsync(timeout);
        }
    }
}
