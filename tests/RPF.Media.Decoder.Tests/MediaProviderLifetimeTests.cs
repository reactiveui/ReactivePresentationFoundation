// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Decoder.Tests;

/// <summary>Checks ownership retirement without loading native libraries or creating audio devices.</summary>
public sealed class MediaProviderLifetimeTests
{
    /// <summary>The finite native-free actor teardown timeout in seconds.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>Disposing an unused provider rejects later valid admissions without creating an actor.</summary>
    /// <returns>Completion of lifetime assertions.</returns>
    [Test]
    public async Task DisposedProviderRejectsNewSources()
    {
        var provider = new FFmpegMediaProvider();
        await provider.DisposeAsync();
        var request = new MediaOpenRequest(
            new Uri(Path.GetFullPath("unused-local-fixture.mp4")),
            1,
            MediaTransport.Pause,
            MediaMix.Default,
            1,
            false,
            MediaResourceBudget.Default);
        Exception? admissionFailure = null;
        try
        {
            await using var unexpected = await provider.OpenAsync(request, CancellationToken.None);
        }
        catch (Exception exception)
        {
            admissionFailure = exception;
        }

        await provider.DisposeAsync();
        await Assert.That(admissionFailure is ObjectDisposedException).IsTrue();
        await Assert.That(provider.ActiveNativeClientThreads).IsEqualTo(0);
    }

    /// <summary>An already-cancelled admission retires on its actor before any native call; late wakes remain safe.</summary>
    /// <returns>Completion of lifetime assertions.</returns>
    [Test]
    public async Task CancelledSessionRetiresBeforeNativeInitialization()
    {
        var actor = new FFmpegMediaActor();
        var path = Path.GetFullPath("unused-cancelled-fixture.mp4");
        var request = new MediaOpenRequest(
            new Uri(path),
            1,
            MediaTransport.Pause,
            MediaMix.Default,
            1,
            false,
            MediaResourceBudget.Default);
        var session = new FFmpegMediaSession(actor, request, path, new CancellationToken(true));
        var open = session.Start().AsTask();
        Exception? openingFailure = null;
        try
        {
            await open.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception exception)
        {
            openingFailure = exception;
        }

        await session.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await actor.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        session.Cancel();
        actor.Wake();
        await actor.DisposeAsync();
        await Assert.That(openingFailure is OperationCanceledException).IsTrue();
        await Assert.That(actor.ActiveThreads).IsEqualTo(0);
    }
}
