// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies delay parameter defaults and feedback dependency ordering.</summary>
public sealed partial class ServoWebAudioEngineTests
{
    /// <summary>Requires NaN modulation to restore the standard delay default for both creation paths.</summary>
    /// <param name="useConstructor">Whether to create the node through its constructor.</param>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DelayNaNModulationUsesStandardDefault(bool useConstructor)
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 128, 48000);
            const delay = useConstructor
                ? new DelayNode(context, {delayTime: 32 / 48000})
                : context.createDelay();
            if (!useConstructor) delay.delayTime.value = 32 / 48000;
            const buffer = context.createBuffer(1, 128, 48000);
            buffer.getChannelData(0)[0] = 1;
            const source = context.createBufferSource();
            source.buffer = buffer;
            const parameterBuffer = context.createBuffer(1, 128, 48000);
            parameterBuffer.getChannelData(0).fill(NaN);
            const parameter = context.createBufferSource();
            parameter.buffer = parameterBuffer;
            source.connect(delay);
            parameter.connect(delay.delayTime);
            delay.connect(context.destination);
            source.start();
            parameter.start();
            const rendered = await context.startRendering();
            return {samples: Array.from(rendered.getChannelData(0))};
            """;
        const int FrameCount = 128;
        var result = await RunScenarioAsync(SelectCreationPath(Script, useConstructor));
        var expected = new double[FrameCount];
        expected[0] = 1;
        await AssertSamplesAsync(result.GetProperty(SamplesKey), expected);
    }

    /// <summary>Requires cyclic readers to consume current parameter data without consuming audio prematurely.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task DelayFeedbackRetainsAudioAndParameterDependencyOrdering()
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 768, 48000);
            const buffer = context.createBuffer(1, 512, 48000);
            buffer.getChannelData(0).fill(256 / 48000);
            const source = context.createBufferSource();
            source.buffer = buffer;
            const delay = context.createDelay();
            const feedback = context.createGain();
            feedback.gain.value = 0;
            source.connect(delay);
            source.connect(delay.delayTime);
            delay.connect(feedback);
            feedback.connect(delay);
            delay.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            return {samples: Array.from(rendered.getChannelData(0).slice(0, 384))};
            """;
        const int FrameCount = 384;
        const int DelayFrames = 256;
        const double Signal = (double)DelayFrames / SampleRate;
        var result = await RunScenarioAsync(Script);
        var expected = new double[FrameCount];
        Array.Fill(expected, Signal, DelayFrames, FrameCount - DelayFrames);
        await AssertSamplesAsync(result.GetProperty(SamplesKey), expected);
    }
}
