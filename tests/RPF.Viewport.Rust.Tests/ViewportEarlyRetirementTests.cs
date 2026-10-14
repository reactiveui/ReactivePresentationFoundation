// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust.Tests;

/// <summary>Checks actual actor allocation survives an early subscriber's newer request without polling it back into existence.</summary>
public sealed class ViewportEarlyRetirementTests
{
    /// <summary>The obsolete initial render followed by the genuine newer requested render.</summary>
    private const int ExpectedRenderCalls = 2;

    /// <summary>Fences old retirement after a newer request was admitted while actual native startup was blocked.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlySubscriberPreservesNewerNativeRequest()
    {
        using var api = new TestNativeApi();
        var provider = new RustViewportProvider(() => api);
        var visual = TestViewport.Create();
        var source = TestViewport.Source(visual);
        var reentered = false;
        var retirementRevision = 0UL;
        var requestedRevision = 0UL;
        var pixelMatched = false;
        source.TargetRetired += (_, args) =>
        {
            if (reentered)
            {
                return;
            }

            reentered = true;
            retirementRevision = args.TargetRevision;
            using var previous = provider.AcquireFrame(source, 1, 1);
            requestedRevision = source.TargetRevision;
        };
        api.CreateAllowed.Reset();
        try
        {
            using var initial = provider.AcquireFrame(source, 1, 1);
            TestViewport.WaitUntil(() => api.CreateEntered.IsSet);
            ViewportRendering.RetireTarget(source);
            api.CreateAllowed.Set();

            // Do not AcquireFrame here: repeated acquisition would hide a discarded request by resubmitting it.
            TestViewport.WaitUntil(() => api.RenderCalls >= ExpectedRenderCalls);
            using var current = TestViewport.Frame(provider, source);
            pixelMatched = Marshal.ReadByte(current.PixelAddress) == checked((byte)(current.Sequence & byte.MaxValue));
        }
        finally
        {
            api.CreateAllowed.Set();
            provider.Dispose();
            TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        }

        await Assert.That(reentered).IsTrue();
        await Assert.That(requestedRevision > retirementRevision).IsTrue();
        await Assert.That(api.RenderCalls).IsEqualTo(ExpectedRenderCalls);
        await Assert.That(pixelMatched).IsTrue();
        await Assert.That(api.ReleasedFrames).IsEqualTo(ExpectedRenderCalls);
    }
}
