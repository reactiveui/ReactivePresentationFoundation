// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies silent-input shaping and independent stereo resampling.</summary>
public sealed partial class ServoWebAudioEngineTests
{
    /// <summary>Requires a nonzero curve at zero to generate audio without an input connection.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task WaveShaperUnconnectedSilenceProducesCurveValue()
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 256, 48000);
            const node = new WaveShaperNode(context, {curve: new Float32Array([0.25, 0.25])});
            node.connect(context.destination);
            const rendered = await context.startRendering();
            return {samples: Array.from(rendered.getChannelData(0))};
            """;
        var result = await RunScenarioAsync(Script);
        foreach (var sample in result.GetProperty(SamplesKey).EnumerateArray())
        {
            await AssertNearAsync(sample.GetDouble(), ShapedHalfScale);
        }
    }

    /// <summary>Requires oversampled stereo channels to retain separate signal histories.</summary>
    /// <param name="oversample">The actual resampling mode.</param>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    [Arguments("none")]
    [Arguments("2x")]
    [Arguments("4x")]
    public async Task WaveShaperStereoChannelsRemainIndependent(string oversample)
    {
        const string Script = """
            const context = new OfflineAudioContext(2, 4096, 48000);
            const buffer = context.createBuffer(2, 4096, 48000);
            buffer.getChannelData(0).fill(-0.5);
            const source = context.createBufferSource();
            source.buffer = buffer;
            const node = new WaveShaperNode(context, {
                curve: new Float32Array([1, 0.25, 0, 0.25, 1]), oversample
            });
            source.connect(node);
            node.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            return {
                left: Array.from(rendered.getChannelData(0).slice(2048, 2176)),
                right: Array.from(rendered.getChannelData(1).slice(2048, 2176))
            };
            """;
        var result = await RunScenarioAsync($"const oversample = {JsonSerializer.Serialize(oversample)};\n{Script}");
        var left = result.GetProperty(LeftKey);
        var right = result.GetProperty(RightKey);
        foreach (var sample in left.EnumerateArray())
        {
            await AssertNearAsync(sample.GetDouble(), ShapedHalfScale);
        }

        foreach (var sample in right.EnumerateArray())
        {
            await AssertNearAsync(sample.GetDouble(), 0);
        }
    }
}
