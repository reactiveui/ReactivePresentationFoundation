// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies compressor parameter fallbacks and shared stereo gain.</summary>
public sealed partial class ServoWebAudioEngineTests
{
    /// <summary>Requires NaN threshold modulation to restore the standard default regardless of constructor options.</summary>
    /// <param name="useConstructor">Whether to use the parameterized constructor.</param>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompressorNaNModulationUsesStandardThreshold(bool useConstructor)
    {
        const string Script = """
            async function render(useConstructor, modulate) {
                const context = new OfflineAudioContext(1, 12288, 48000);
                const node = useConstructor
                    ? new DynamicsCompressorNode(context, {threshold: -40})
                    : context.createDynamicsCompressor();
                node.threshold.value = modulate ? -40 : -24;
                node.knee.value = 0;
                node.ratio.value = 20;
                node.attack.value = 0;
                const buffer = context.createBuffer(1, 12288, 48000);
                buffer.getChannelData(0).fill(1);
                const source = context.createBufferSource();
                source.buffer = buffer;
                source.connect(node);
                if (modulate) {
                    const parameterBuffer = context.createBuffer(1, 12288, 48000);
                    parameterBuffer.getChannelData(0).fill(NaN);
                    const parameter = context.createBufferSource();
                    parameter.buffer = parameterBuffer;
                    parameter.connect(node.threshold);
                    parameter.start();
                }
                node.connect(context.destination);
                source.start();
                const rendered = await context.startRendering();
                return Array.from(rendered.getChannelData(0).slice(8192, 8320));
            }
            return {baseline: await render(false, false), actual: await render(useConstructor, true)};
            """;
        var result = await RunScenarioAsync(SelectCreationPath(Script, useConstructor));
        var baseline = result.GetProperty(BaselineKey);
        var actual = result.GetProperty(ActualKey);
        await Assert.That(baseline[0].GetDouble()).IsGreaterThan(0);
        await Assert.That(actual.GetArrayLength()).IsEqualTo(baseline.GetArrayLength());
        for (var index = 0; index < baseline.GetArrayLength(); index++)
        {
            await AssertNearAsync(actual[index].GetDouble(), baseline[index].GetDouble());
        }
    }

    /// <summary>Requires a common compressor gain to preserve unequal stereo input levels.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task CompressorStereoSignalPreservesBalance()
    {
        const string Script = """
            const context = new OfflineAudioContext(2, 12288, 48000);
            const buffer = context.createBuffer(2, 12288, 48000);
            buffer.getChannelData(0).fill(1);
            buffer.getChannelData(1).fill(0.01);
            const source = context.createBufferSource();
            source.buffer = buffer;
            const node = new DynamicsCompressorNode(context, {
                threshold: -40, knee: 0, ratio: 20, attack: 0
            });
            source.connect(node);
            node.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            const left = Array.from(rendered.getChannelData(0).slice(8192, 8320));
            const right = Array.from(rendered.getChannelData(1).slice(8192, 8320));
            return {left, right, finite: left.every(Number.isFinite) && right.every(Number.isFinite)};
            """;
        const double StereoRatio = 0.01;
        var result = await RunScenarioAsync(Script);
        var left = result.GetProperty(LeftKey);
        var right = result.GetProperty(RightKey);
        await Assert.That(result.GetProperty(FiniteKey).GetBoolean()).IsTrue();
        await Assert.That(left[0].GetDouble()).IsGreaterThan(0);
        await Assert.That(right.GetArrayLength()).IsEqualTo(left.GetArrayLength());
        for (var index = 0; index < left.GetArrayLength(); index++)
        {
            await AssertNearAsync(right[index].GetDouble(), left[index].GetDouble() * StereoRatio);
        }
    }
}
